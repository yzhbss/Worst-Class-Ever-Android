using System;
using System.Security.Cryptography;
using System.Text;
using Mirror.BouncyCastle.Asn1.Sec;
using Mirror.BouncyCastle.Asn1.X9;
using Mirror.BouncyCastle.Crypto;
using Mirror.BouncyCastle.Crypto.Generators;
using Mirror.BouncyCastle.Crypto.Parameters;
using Mirror.BouncyCastle.Crypto.Signers;
using Mirror.BouncyCastle.Math;
using Mirror.BouncyCastle.Math.EC;
using Mirror.BouncyCastle.Pkcs;
using Mirror.BouncyCastle.Security;
using Mirror.BouncyCastle.X509;

public sealed class EdgegapConnectionKey : IDisposable
{
	private AsymmetricCipherKeyPair mKeyPair;

	private readonly string mPublicJwk;

	public string Thumbprint { get; }

	public JSONObject PublicJwk => EdgegapJson.Parse(mPublicJwk);

	public byte[] PrivateKeyDer => PrivateKeyInfoFactory.CreatePrivateKeyInfo(RequireKey().Private).GetEncoded();

	public byte[] PublicKeyDer => SubjectPublicKeyInfoFactory.CreateSubjectPublicKeyInfo(RequireKey().Public).GetEncoded();

	private EdgegapConnectionKey(AsymmetricCipherKeyPair pair)
	{
		mKeyPair = pair;
		Mirror.BouncyCastle.Math.EC.ECPoint eCPoint = ((ECPublicKeyParameters)pair.Public).Q.Normalize();
		JSONObject jSONObject = new JSONObject
		{
			["kty"] = "EC",
			["crv"] = "P-256",
			["x"] = Base64Url(eCPoint.AffineXCoord.GetEncoded()),
			["y"] = Base64Url(eCPoint.AffineYCoord.GetEncoded())
		};
		mPublicJwk = jSONObject.ToString();
		Thumbprint = GetThumbprint(jSONObject);
	}

	public static EdgegapConnectionKey Create()
	{
		X9ECParameters byName = SecNamedCurves.GetByName("secp256r1");
		ECKeyPairGenerator eCKeyPairGenerator = new ECKeyPairGenerator();
		eCKeyPairGenerator.Init(new ECKeyGenerationParameters(new ECDomainParameters(byName.Curve, byName.G, byName.N, byName.H), new SecureRandom()));
		return new EdgegapConnectionKey(eCKeyPairGenerator.GenerateKeyPair());
	}

	public static string GetThumbprint(JSONNode publicJwk)
	{
		JSONObject jSONObject = EdgegapJson.Object(publicJwk);
		if (jSONObject.Count != 4 || EdgegapJson.String(jSONObject, "kty") != "EC" || EdgegapJson.String(jSONObject, "crv") != "P-256")
		{
			throw new EdgegapApiException("INVALID_CONNECTION_KEY", 0L);
		}
		string text = EdgegapJson.String(jSONObject, "x", 43);
		string text2 = EdgegapJson.String(jSONObject, "y", 43);
		byte[] array = DecodeBase64Url(text, 32);
		byte[] array2 = DecodeBase64Url(text2, 32);
		if (array.Length != 32 || array2.Length != 32)
		{
			throw new EdgegapApiException("INVALID_CONNECTION_KEY", 0L);
		}
		try
		{
			X9ECParameters byName = SecNamedCurves.GetByName("secp256r1");
			byte[] array3 = new byte[65];
			array3[0] = 4;
			Buffer.BlockCopy(array, 0, array3, 1, 32);
			Buffer.BlockCopy(array2, 0, array3, 33, 32);
			Mirror.BouncyCastle.Math.EC.ECPoint eCPoint = byName.Curve.DecodePoint(array3);
			if (eCPoint.IsInfinity || !eCPoint.IsValid())
			{
				throw new FormatException();
			}
		}
		catch (Exception)
		{
			throw new EdgegapApiException("INVALID_CONNECTION_KEY", 0L);
		}
		using SHA256 sHA = SHA256.Create();
		return Base64Url(sHA.ComputeHash(Encoding.UTF8.GetBytes("{\"crv\":\"P-256\",\"kty\":\"EC\",\"x\":\"" + text + "\",\"y\":\"" + text2 + "\"}")));
	}

	public string SignConfirmation(JSONObject verifiedAdmission, string purpose, TimeSpan admissionAge)
	{
		string text = EdgegapJson.String(verifiedAdmission, "role");
		if (EdgegapJson.String(verifiedAdmission, "purpose") != "connect" || GetThumbprint(verifiedAdmission["connectionKey"]) != Thumbprint || ((purpose != "hostReady" || text != "Host") && (purpose != "commitAdmission" || text != "Player")))
		{
			throw new EdgegapApiException("INVALID_CONFIRMATION", 0L);
		}
		long num = EdgegapJson.Integer(verifiedAdmission, "iat", 0L);
		long num2 = EdgegapJson.Integer(verifiedAdmission, "exp", 1L);
		long num3 = admissionAge.Ticks / 10000000;
		if (admissionAge < TimeSpan.Zero || num3 >= num2 - num)
		{
			throw new EdgegapApiException("PROOF_EXPIRED", 0L);
		}
		long num4 = num + num3;
		JSONObject jSONObject = new JSONObject
		{
			["purpose"] = purpose,
			["roomId"] = EdgegapJson.String(verifiedAdmission, "roomId"),
			["generation"] = EdgegapJson.String(verifiedAdmission, "generation"),
			["admissionId"] = EdgegapJson.String(verifiedAdmission, "admissionId"),
			["steamId"] = EdgegapJson.String(verifiedAdmission, "steamId"),
			["nonce"] = EdgegapJson.String(verifiedAdmission, "nonce"),
			["iat"] = num4,
			["exp"] = Math.Min(num4 + 45, num2)
		};
		if (purpose == "commitAdmission")
		{
			jSONObject["hostKeyThumbprint"] = EdgegapJson.String(verifiedAdmission, "hostKeyThumbprint");
		}
		string text2 = Base64Url(Encoding.UTF8.GetBytes("{\"alg\":\"ES256\",\"typ\":\"JWT\"}")) + "." + Base64Url(Encoding.UTF8.GetBytes(jSONObject.ToString()));
		using SHA256 sHA = SHA256.Create();
		ECDsaSigner eCDsaSigner = new ECDsaSigner();
		eCDsaSigner.Init(forSigning: true, new ParametersWithRandom(RequireKey().Private, new SecureRandom()));
		BigInteger[] array = eCDsaSigner.GenerateSignature(sHA.ComputeHash(Encoding.ASCII.GetBytes(text2)));
		byte[] array2 = new byte[64];
		CopyInteger(array[0], array2, 0);
		CopyInteger(array[1], array2, 32);
		return text2 + "." + Base64Url(array2);
	}

	private static void CopyInteger(BigInteger value, byte[] target, int offset)
	{
		byte[] array = value.ToByteArrayUnsigned();
		if (array.Length > 32)
		{
			throw new EdgegapApiException("INVALID_SIGNATURE", 0L);
		}
		Buffer.BlockCopy(array, 0, target, offset + 32 - array.Length, array.Length);
	}

	private AsymmetricCipherKeyPair RequireKey()
	{
		return mKeyPair ?? throw new ObjectDisposedException("EdgegapConnectionKey");
	}

	public void Dispose()
	{
		mKeyPair = null;
	}

	public static string Base64Url(byte[] bytes)
	{
		return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	public static byte[] DecodeBase64Url(string value, int maxBytes)
	{
		if (string.IsNullOrEmpty(value) || value.Length > (maxBytes * 4 + 2) / 3)
		{
			throw new EdgegapApiException("INVALID_PROOF", 0L);
		}
		foreach (char c in value)
		{
			if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z') && (c < '0' || c > '9') && c != '-' && c != '_')
			{
				throw new EdgegapApiException("INVALID_PROOF", 0L);
			}
		}
		try
		{
			string text = value.Replace('-', '+').Replace('_', '/');
			byte[] array = Convert.FromBase64String(text.PadRight((text.Length + 3) / 4 * 4, '='));
			if (array.Length > maxBytes || Base64Url(array) != value)
			{
				throw new FormatException();
			}
			return array;
		}
		catch (Exception)
		{
			throw new EdgegapApiException("INVALID_PROOF", 0L);
		}
	}
}

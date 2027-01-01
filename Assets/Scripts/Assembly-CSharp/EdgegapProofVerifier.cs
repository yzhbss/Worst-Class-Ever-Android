using System;
using System.Collections.Generic;
using System.Text;
using Mirror.BouncyCastle.Crypto.Parameters;
using Mirror.BouncyCastle.Crypto.Signers;

public sealed class EdgegapProofVerifier
{
	private readonly Dictionary<string, Ed25519PublicKeyParameters> mKeys = new Dictionary<string, Ed25519PublicKeyParameters>();

	private readonly string mIssuer;

	private readonly string mAudience;

	private readonly Func<long> mReadUnixSeconds;

	public EdgegapProofVerifier(JSONObject jwks, string issuer = "school-edgegap", string audience = "school-edgegap-game", Func<long> readUnixSeconds = null)
	{
		mIssuer = issuer;
		mAudience = audience;
		mReadUnixSeconds = readUnixSeconds ?? ((Func<long>)(() => DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
		JSONArray jSONArray = jwks["keys"] as JSONArray;
		if (jSONArray == null || jSONArray.Count == 0 || jSONArray.Count > 8)
		{
			throw new EdgegapApiException("INVALID_JWKS", 0L);
		}
		foreach (JSONNode value in jSONArray.Values)
		{
			string key = EdgegapJson.String(value, "kid", 128);
			if (EdgegapJson.String(value, "kty") != "OKP" || EdgegapJson.String(value, "crv") != "Ed25519" || EdgegapJson.String(value, "alg") != "EdDSA" || EdgegapJson.String(value, "use") != "sig" || mKeys.ContainsKey(key) || value.HasKey("d"))
			{
				throw new EdgegapApiException("INVALID_JWKS", 0L);
			}
			byte[] array = EdgegapConnectionKey.DecodeBase64Url(EdgegapJson.String(value, "x", 43), 32);
			if (array.Length != 32)
			{
				throw new EdgegapApiException("INVALID_JWKS", 0L);
			}
			mKeys.Add(key, new Ed25519PublicKeyParameters(array, 0));
		}
	}

	public JSONObject Verify(string token, string purpose, string roomId = null, string generation = null)
	{
		try
		{
			if (string.IsNullOrEmpty(token) || token.Length > 16384 || (purpose != "connect" && purpose != "roomDescriptor" && purpose != "requestAdmission"))
			{
				throw new FormatException();
			}
			string[] array = token.Split('.');
			if (array.Length != 3)
			{
				throw new FormatException();
			}
			UTF8Encoding uTF8Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
			JSONObject jSONObject = EdgegapJson.Parse(uTF8Encoding.GetString(EdgegapConnectionKey.DecodeBase64Url(array[0], 1024)));
			if (jSONObject.Count != 3 || EdgegapJson.String(jSONObject, "alg") != "EdDSA" || EdgegapJson.String(jSONObject, "typ") != "JWT" || !mKeys.TryGetValue(EdgegapJson.String(jSONObject, "kid", 128), out var value))
			{
				throw new FormatException();
			}
			byte[] array2 = EdgegapConnectionKey.DecodeBase64Url(array[2], 64);
			byte[] bytes = Encoding.ASCII.GetBytes(array[0] + "." + array[1]);
			Ed25519Signer ed25519Signer = new Ed25519Signer();
			ed25519Signer.Init(forSigning: false, value);
			ed25519Signer.BlockUpdate(bytes, 0, bytes.Length);
			if (array2.Length != 64 || !ed25519Signer.VerifySignature(array2))
			{
				throw new FormatException();
			}
			JSONObject jSONObject2 = EdgegapJson.Parse(uTF8Encoding.GetString(EdgegapConnectionKey.DecodeBase64Url(array[1], 8192)));
			long num = mReadUnixSeconds();
			long num2 = EdgegapJson.Integer(jSONObject2, "iat", 0L);
			long num3 = EdgegapJson.Integer(jSONObject2, "exp", 0L);
			if (EdgegapJson.String(jSONObject2, "iss") != mIssuer || EdgegapJson.String(jSONObject2, "aud") != mAudience || EdgegapJson.String(jSONObject2, "purpose") != purpose || num2 > num + 5 || num3 <= num || num3 <= num2 || num3 - num2 > ((purpose == "requestAdmission") ? 301 : ((purpose == "roomDescriptor") ? 61 : 601)) || (roomId != null && EdgegapJson.String(jSONObject2, "roomId") != roomId) || (generation != null && EdgegapJson.String(jSONObject2, "generation") != generation))
			{
				throw new FormatException();
			}
			EdgegapJson.String(jSONObject2, "roomId", 64);
			EdgegapJson.String(jSONObject2, "generation", 64);
			if (purpose != "connect" && EdgegapJson.String(jSONObject2, "provider") != "edgegap")
			{
				throw new FormatException();
			}
			return jSONObject2;
		}
		catch (Exception)
		{
			throw new EdgegapApiException("INVALID_PROOF", 0L);
		}
	}

	public JSONObject VerifyDescriptor(string token, string roomId, string generation, string clientVersion)
	{
		JSONObject jSONObject = Verify(token, "roomDescriptor", roomId, generation);
		if (EdgegapJson.String(jSONObject, "clientVersion", 64) != clientVersion || !ulong.TryParse(EdgegapJson.String(jSONObject, "ownerSteamId", 20), out var result) || result == 0L)
		{
			throw new EdgegapApiException("INVALID_PROOF", 0L);
		}
		EdgegapConnectionKey.GetThumbprint(jSONObject["hostConnectionKey"]);
		return jSONObject;
	}

	public JSONObject VerifyAdmission(string token, string roomId, string generation, string role, string peerKeyThumbprint, string hostKeyThumbprint, string expectedSteamId = null)
	{
		JSONObject jSONObject = Verify(token, "connect", roomId, generation);
		string text = EdgegapJson.String(jSONObject, "steamId", 20);
		if (EdgegapJson.String(jSONObject, "role") != role || (role != "Host" && role != "Player") || !ulong.TryParse(text, out var result) || result == 0L || (expectedSteamId != null && text != expectedSteamId) || EdgegapConnectionKey.GetThumbprint(jSONObject["connectionKey"]) != peerKeyThumbprint || EdgegapJson.String(jSONObject, "hostKeyThumbprint", 43) != hostKeyThumbprint)
		{
			throw new EdgegapApiException("INVALID_PROOF", 0L);
		}
		EdgegapJson.String(jSONObject, "admissionId", 64);
		EdgegapConnectionKey.DecodeBase64Url(EdgegapJson.String(jSONObject, "nonce", 128), 96);
		return jSONObject;
	}
}

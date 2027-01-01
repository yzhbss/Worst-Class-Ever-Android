using System;
using System.Text;
using Mirror.BouncyCastle.Asn1.Sec;
using Mirror.BouncyCastle.Asn1.X509;
using Mirror.BouncyCastle.Asn1.X9;
using Mirror.BouncyCastle.Crypto.Operators;
using Mirror.BouncyCastle.Crypto.Parameters;
using Mirror.BouncyCastle.Math;
using Mirror.BouncyCastle.Math.EC;
using Mirror.BouncyCastle.Security;
using Mirror.BouncyCastle.Tls;
using Mirror.BouncyCastle.Tls.Crypto;
using Mirror.BouncyCastle.Tls.Crypto.Impl.BC;
using Mirror.BouncyCastle.X509;

internal sealed class EdgegapDtlsIdentity
{
	internal readonly ECPrivateKeyParameters PrivateKey;

	internal readonly byte[] CertificateDer;

	internal readonly string Thumbprint;

	internal static readonly SignatureAndHashAlgorithm Signature = new SignatureAndHashAlgorithm(4, 3);

	internal EdgegapDtlsIdentity(byte[] privateKeyDer, byte[] publicKeyDer)
	{
		if (privateKeyDer == null || privateKeyDer.Length < 32 || privateKeyDer.Length > 2048 || publicKeyDer == null || publicKeyDer.Length < 32 || publicKeyDer.Length > 1024)
		{
			throw new ArgumentException("Invalid DTLS identity.");
		}
		try
		{
			PrivateKey = PrivateKeyFactory.CreateKey(privateKeyDer) as ECPrivateKeyParameters;
			ECPublicKeyParameters eCPublicKeyParameters = PublicKeyFactory.CreateKey(publicKeyDer) as ECPublicKeyParameters;
			ValidatePublicKey(eCPublicKeyParameters);
			if (PrivateKey == null || !PrivateKey.Parameters.Equals(eCPublicKeyParameters.Parameters) || !PrivateKey.Parameters.G.Multiply(PrivateKey.D).Normalize().Equals(eCPublicKeyParameters.Q.Normalize()))
			{
				throw new ArgumentException();
			}
			Thumbprint = GetThumbprint(eCPublicKeyParameters);
			X509V3CertificateGenerator x509V3CertificateGenerator = new X509V3CertificateGenerator();
			x509V3CertificateGenerator.SetSerialNumber(new BigInteger(128, new SecureRandom()).Add(BigInteger.One));
			x509V3CertificateGenerator.SetIssuerDN(new X509Name("CN=Edgegap connection"));
			x509V3CertificateGenerator.SetSubjectDN(new X509Name("CN=Edgegap connection"));
			x509V3CertificateGenerator.SetNotBefore(DateTime.UtcNow.AddDays(-1.0));
			x509V3CertificateGenerator.SetNotAfter(DateTime.UtcNow.AddDays(7.0));
			x509V3CertificateGenerator.SetPublicKey(eCPublicKeyParameters);
			x509V3CertificateGenerator.AddExtension(X509Extensions.BasicConstraints, critical: true, new BasicConstraints(cA: false));
			x509V3CertificateGenerator.AddExtension(X509Extensions.KeyUsage, critical: true, new KeyUsage(128));
			CertificateDer = x509V3CertificateGenerator.Generate(new Asn1SignatureFactory("SHA256withECDSA", PrivateKey)).GetEncoded();
		}
		catch
		{
			throw new ArgumentException("Invalid DTLS identity.");
		}
	}

	private static void ValidatePublicKey(ECPublicKeyParameters key)
	{
		X9ECParameters byName = SecNamedCurves.GetByName("secp256r1");
		if (key == null || !key.Parameters.Curve.Equals(byName.Curve) || !key.Parameters.G.Equals(byName.G) || !key.Parameters.N.Equals(byName.N) || !key.Parameters.H.Equals(byName.H) || key.Q.IsInfinity || !key.Q.IsValid())
		{
			throw new ArgumentException("Invalid peer certificate.");
		}
	}

	private static string GetThumbprint(ECPublicKeyParameters key)
	{
		ECPoint eCPoint = key.Q.Normalize();
		string s = "{\"crv\":\"P-256\",\"kty\":\"EC\",\"x\":\"" + Base64Url(eCPoint.AffineXCoord.GetEncoded()) + "\",\"y\":\"" + Base64Url(eCPoint.AffineYCoord.GetEncoded()) + "\"}";
		return Base64Url(DigestUtilities.CalculateDigest("SHA-256", Encoding.ASCII.GetBytes(s)));
	}

	private static string Base64Url(byte[] bytes)
	{
		return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-')
			.Replace('/', '_');
	}

	internal static string ValidateCertificate(Certificate chain, string expectedThumbprint = null)
	{
		try
		{
			if (chain == null || chain.Length != 1)
			{
				throw new ArgumentException();
			}
			byte[] encoded = chain.GetCertificateAt(0).GetEncoded();
			if (encoded.Length > 2048)
			{
				throw new ArgumentException();
			}
			X509Certificate x509Certificate = new X509CertificateParser().ReadCertificate(encoded);
			ECPublicKeyParameters key = x509Certificate.GetPublicKey() as ECPublicKeyParameters;
			ValidatePublicKey(key);
			x509Certificate.CheckValidity();
			x509Certificate.Verify(key);
			bool[] keyUsage = x509Certificate.GetKeyUsage();
			if (keyUsage == null || !keyUsage[0] || x509Certificate.GetBasicConstraints() != -1)
			{
				throw new ArgumentException();
			}
			string thumbprint = GetThumbprint(key);
			if (expectedThumbprint != null && !string.Equals(thumbprint, expectedThumbprint, StringComparison.Ordinal))
			{
				throw new ArgumentException();
			}
			return thumbprint;
		}
		catch
		{
			throw new TlsFatalAlert(42);
		}
	}

	internal TlsCredentialedSigner Credentials(TlsContext context, BcTlsCrypto crypto)
	{
		return new BcDefaultTlsCredentialedSigner(new TlsCryptoParameters(context), crypto, PrivateKey, new Certificate(new TlsCertificate[1] { crypto.CreateCertificate(CertificateDer) }), Signature);
	}
}

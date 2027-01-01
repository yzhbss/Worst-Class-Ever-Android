using System.Collections.Generic;
using Mirror.BouncyCastle.Asn1.X509;
using Mirror.BouncyCastle.Tls;
using Mirror.BouncyCastle.Tls.Crypto.Impl.BC;

internal sealed class EdgegapDtlsServer : DefaultTlsServer
{
	private readonly EdgegapDtlsIdentity mIdentity;

	private readonly BcTlsCrypto mCrypto;

	internal string PeerThumbprint { get; private set; }

	internal byte[] ChannelBinding { get; private set; }

	internal EdgegapDtlsServer(EdgegapDtlsIdentity identity)
		: this(identity, new BcTlsCrypto())
	{
	}

	private EdgegapDtlsServer(EdgegapDtlsIdentity identity, BcTlsCrypto crypto)
		: base(crypto)
	{
		mIdentity = identity;
		mCrypto = crypto;
	}

	protected override ProtocolVersion[] GetSupportedVersions()
	{
		return new ProtocolVersion[1] { ProtocolVersion.DTLSv12 };
	}

	protected override int[] GetSupportedCipherSuites()
	{
		return new int[1] { 49195 };
	}

	public override int[] GetSupportedGroups()
	{
		return new int[1] { 23 };
	}

	public override int GetHandshakeTimeoutMillis()
	{
		return 10000;
	}

	public override int GetMaxCertificateChainLength()
	{
		return 1;
	}

	public override int GetMaxHandshakeMessageSize()
	{
		return 8192;
	}

	public override bool RequiresExtendedMasterSecret()
	{
		return true;
	}

	public override void NotifyHandshakeComplete()
	{
		base.NotifyHandshakeComplete();
		ChannelBinding = m_context.ExportKeyingMaterial("EXPORTER-Edgegap-DTLS-Channel-Binding-v1", null, 32);
	}

	protected override TlsCredentialedSigner GetECDsaSignerCredentials()
	{
		return mIdentity.Credentials(m_context, mCrypto);
	}

	public override CertificateRequest GetCertificateRequest()
	{
		return new CertificateRequest(new short[1] { 64 }, new SignatureAndHashAlgorithm[1] { EdgegapDtlsIdentity.Signature }, new List<X509Name>());
	}

	public override void NotifyClientCertificate(Certificate certificate)
	{
		PeerThumbprint = EdgegapDtlsIdentity.ValidateCertificate(certificate);
	}
}

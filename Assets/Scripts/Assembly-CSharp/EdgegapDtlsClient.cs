using System;
using System.Collections.Generic;
using Mirror.BouncyCastle.Tls;
using Mirror.BouncyCastle.Tls.Crypto.Impl.BC;

internal sealed class EdgegapDtlsClient : DefaultTlsClient, TlsAuthentication
{
	private readonly EdgegapDtlsIdentity mIdentity;

	private readonly string mExpected;

	private readonly BcTlsCrypto mCrypto;

	internal string PeerThumbprint { get; private set; }

	internal byte[] ChannelBinding { get; private set; }

	internal EdgegapDtlsClient(EdgegapDtlsIdentity identity, string expected)
		: this(identity, expected, new BcTlsCrypto())
	{
	}

	private EdgegapDtlsClient(EdgegapDtlsIdentity identity, string expected, BcTlsCrypto crypto)
		: base(crypto)
	{
		mIdentity = identity;
		mExpected = expected;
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

	protected override IList<int> GetSupportedGroups(IList<int> roles)
	{
		return new int[1] { 23 };
	}

	public override int GetHandshakeTimeoutMillis()
	{
		return 40000;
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

	public override TlsAuthentication GetAuthentication()
	{
		return this;
	}

	public override void NotifyHandshakeComplete()
	{
		base.NotifyHandshakeComplete();
		ChannelBinding = m_context.ExportKeyingMaterial("EXPORTER-Edgegap-DTLS-Channel-Binding-v1", null, 32);
	}

	public void NotifyServerCertificate(TlsServerCertificate certificate)
	{
		PeerThumbprint = EdgegapDtlsIdentity.ValidateCertificate(certificate.Certificate, mExpected);
	}

	public TlsCredentials GetClientCredentials(CertificateRequest request)
	{
		if (request.CertificateTypes == null || Array.IndexOf(request.CertificateTypes, (short)64) < 0 || request.SupportedSignatureAlgorithms == null || !request.SupportedSignatureAlgorithms.Contains(EdgegapDtlsIdentity.Signature))
		{
			throw new TlsFatalAlert(40);
		}
		return mIdentity.Credentials(m_context, mCrypto);
	}
}

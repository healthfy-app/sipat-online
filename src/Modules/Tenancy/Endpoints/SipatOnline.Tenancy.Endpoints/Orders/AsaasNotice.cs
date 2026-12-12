namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>A notice of Asaas, in the one field that is read: which payment it is about. The rest is asked of Asaas itself.</summary>
public sealed record AsaasNotice(AsaasNoticePayment? Payment);

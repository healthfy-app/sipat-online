namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>A notice of PicPay, in the one field that is read: which charge it is about. The rest is asked of PicPay itself.</summary>
public sealed record PicPayNotice(PicPayNoticeData? Data);

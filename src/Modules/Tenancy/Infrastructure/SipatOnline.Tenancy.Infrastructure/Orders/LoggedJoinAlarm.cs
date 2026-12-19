using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The alarm as a warning in the log, with the number of the order and the company to turn off, and never who bought.</summary>
public sealed partial class LoggedJoinAlarm(ILogger<LoggedJoinAlarm> logger) : IJoinAlarm
{
    public void CompanyStayedOn(SiteOrder order, Guid companyId, DomainError error) => LogStayedOn(logger, order.Number, companyId, error.Code);

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "O pedido {Number} do site foi juntado à empresa do cliente, mas a empresa {CompanyId} que ele tinha aberto não foi desligada ({Code}): desligue-a na tela das empresas.")]
    private static partial void LogStayedOn(ILogger logger, string number, Guid companyId, string code);
}

using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SipatOnline.Infrastructure.Migrations
{
    /// <summary>The last signs of the payment account: a notice, an answer of the gateway, a charge, and a failure.</summary>
    [DbContext(typeof(PlatformDbContext))]
    [Migration("20270112100000_AddPaymentPulse")]
    public partial class AddPaymentPulse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(name: "NoticeAt", schema: "tenancy", table: "PaymentAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "AnsweredAt", schema: "tenancy", table: "PaymentAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "ChargedAt", schema: "tenancy", table: "PaymentAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "ChargeFailedAt", schema: "tenancy", table: "PaymentAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<DateTimeOffset>(name: "FailedAt", schema: "tenancy", table: "PaymentAccounts", type: "timestamp with time zone", nullable: true);
            migrationBuilder.AddColumn<int>(name: "Failure", schema: "tenancy", table: "PaymentAccounts", type: "integer", nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NoticeAt", schema: "tenancy", table: "PaymentAccounts");
            migrationBuilder.DropColumn(name: "AnsweredAt", schema: "tenancy", table: "PaymentAccounts");
            migrationBuilder.DropColumn(name: "ChargedAt", schema: "tenancy", table: "PaymentAccounts");
            migrationBuilder.DropColumn(name: "ChargeFailedAt", schema: "tenancy", table: "PaymentAccounts");
            migrationBuilder.DropColumn(name: "FailedAt", schema: "tenancy", table: "PaymentAccounts");
            migrationBuilder.DropColumn(name: "Failure", schema: "tenancy", table: "PaymentAccounts");
        }
    }
}

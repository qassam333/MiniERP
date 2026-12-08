using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FinanceLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Finance");

            migrationBuilder.CreateTable(
                name: "GeneralJournals",
                schema: "Finance",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JournalNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    JournalDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PostedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PostedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    DataAreaId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralJournals", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "MainAccounts",
                schema: "Finance",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AccountType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    DataAreaId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MainAccounts", x => x.RecId);
                });

            migrationBuilder.CreateTable(
                name: "GeneralJournalLines",
                schema: "Finance",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GeneralJournalId = table.Column<long>(type: "bigint", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    MainAccountId = table.Column<long>(type: "bigint", nullable: false),
                    DebitAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    DataAreaId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneralJournalLines", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_GeneralJournalLines_GeneralJournals_GeneralJournalId",
                        column: x => x.GeneralJournalId,
                        principalSchema: "Finance",
                        principalTable: "GeneralJournals",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GeneralJournalLines_MainAccounts_MainAccountId",
                        column: x => x.MainAccountId,
                        principalSchema: "Finance",
                        principalTable: "MainAccounts",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LedgerEntries",
                schema: "Finance",
                columns: table => new
                {
                    RecId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PostingDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MainAccountId = table.Column<long>(type: "bigint", nullable: false),
                    DebitAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CreditAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedDateTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    CompanyId = table.Column<long>(type: "bigint", nullable: false),
                    DataAreaId = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerEntries", x => x.RecId);
                    table.ForeignKey(
                        name: "FK_LedgerEntries_MainAccounts_MainAccountId",
                        column: x => x.MainAccountId,
                        principalSchema: "Finance",
                        principalTable: "MainAccounts",
                        principalColumn: "RecId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GeneralJournalLines_GeneralJournalId_LineNumber",
                schema: "Finance",
                table: "GeneralJournalLines",
                columns: new[] { "GeneralJournalId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GeneralJournalLines_MainAccountId",
                schema: "Finance",
                table: "GeneralJournalLines",
                column: "MainAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_GeneralJournals_CompanyId_JournalNumber",
                schema: "Finance",
                table: "GeneralJournals",
                columns: new[] { "CompanyId", "JournalNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_CompanyId_MainAccountId_PostingDate",
                schema: "Finance",
                table: "LedgerEntries",
                columns: new[] { "CompanyId", "MainAccountId", "PostingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_CompanyId_PostingDate",
                schema: "Finance",
                table: "LedgerEntries",
                columns: new[] { "CompanyId", "PostingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntries_MainAccountId",
                schema: "Finance",
                table: "LedgerEntries",
                column: "MainAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_MainAccounts_CompanyId_AccountNumber",
                schema: "Finance",
                table: "MainAccounts",
                columns: new[] { "CompanyId", "AccountNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GeneralJournalLines",
                schema: "Finance");

            migrationBuilder.DropTable(
                name: "LedgerEntries",
                schema: "Finance");

            migrationBuilder.DropTable(
                name: "GeneralJournals",
                schema: "Finance");

            migrationBuilder.DropTable(
                name: "MainAccounts",
                schema: "Finance");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlockchainStarter.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "blocks",
                columns: table => new
                {
                    Index = table.Column<int>(type: "INTEGER", nullable: false),
                    TimestampUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PreviousHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    MerkleRoot = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Difficulty = table.Column<int>(type: "INTEGER", nullable: false),
                    Nonce = table.Column<long>(type: "INTEGER", nullable: false),
                    MinerAddress = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Hash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blocks", x => x.Index);
                });

            migrationBuilder.CreateTable(
                name: "transactions",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SenderAddress = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    SenderPublicKey = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    RecipientAddress = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    Amount = table.Column<decimal>(type: "TEXT", precision: 18, scale: 8, nullable: false),
                    Fee = table.Column<decimal>(type: "TEXT", precision: 18, scale: 8, nullable: false),
                    Nonce = table.Column<long>(type: "INTEGER", nullable: false),
                    TimestampUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Data = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                    Signature = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    BlockIndex = table.Column<int>(type: "INTEGER", nullable: true),
                    PositionInBlock = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_transactions_blocks_BlockIndex",
                        column: x => x.BlockIndex,
                        principalTable: "blocks",
                        principalColumn: "Index",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_blocks_Hash",
                table: "blocks",
                column: "Hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_transactions_BlockIndex_PositionInBlock",
                table: "transactions",
                columns: new[] { "BlockIndex", "PositionInBlock" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_transactions_RecipientAddress",
                table: "transactions",
                column: "RecipientAddress");

            migrationBuilder.CreateIndex(
                name: "IX_transactions_SenderAddress",
                table: "transactions",
                column: "SenderAddress");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "transactions");

            migrationBuilder.DropTable(
                name: "blocks");
        }
    }
}

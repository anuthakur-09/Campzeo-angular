using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MC.Basic.Persistance.Migrations
{
    /// <inheritdoc />
    public partial class Enquirytosubscription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subscriptions_Organizations_OrganisationId",
                table: "Subscriptions");

            migrationBuilder.AlterColumn<long>(
                name: "OrganisationId",
                table: "Subscriptions",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<long>(
                name: "EnquiryId",
                table: "Subscriptions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_EnquiryId",
                table: "Subscriptions",
                column: "EnquiryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Subscriptions_Enquiries_EnquiryId",
                table: "Subscriptions",
                column: "EnquiryId",
                principalTable: "Enquiries",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Subscriptions_Organizations_OrganisationId",
                table: "Subscriptions",
                column: "OrganisationId",
                principalTable: "Organizations",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Subscriptions_Enquiries_EnquiryId",
                table: "Subscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_Subscriptions_Organizations_OrganisationId",
                table: "Subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_Subscriptions_EnquiryId",
                table: "Subscriptions");

            migrationBuilder.DropColumn(
                name: "EnquiryId",
                table: "Subscriptions");

            migrationBuilder.AlterColumn<long>(
                name: "OrganisationId",
                table: "Subscriptions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Subscriptions_Organizations_OrganisationId",
                table: "Subscriptions",
                column: "OrganisationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

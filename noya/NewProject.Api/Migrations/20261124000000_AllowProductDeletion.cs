using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewProject.Api.Migrations;

public partial class AllowProductDeletion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_CartItems_Products_ProductId",
            table: "CartItems");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_Products_ProductId",
            table: "OrderItems");

        migrationBuilder.AlterColumn<int>(
            name: "ProductId",
            table: "OrderItems",
            type: "int",
            nullable: true,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AddForeignKey(
            name: "FK_CartItems_Products_ProductId",
            table: "CartItems",
            column: "ProductId",
            principalTable: "Products",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_Products_ProductId",
            table: "OrderItems",
            column: "ProductId",
            principalTable: "Products",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_CartItems_Products_ProductId",
            table: "CartItems");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_Products_ProductId",
            table: "OrderItems");

        migrationBuilder.AlterColumn<int>(
            name: "ProductId",
            table: "OrderItems",
            type: "int",
            nullable: false,
            defaultValue: 0,
            oldClrType: typeof(int),
            oldType: "int",
            oldNullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_CartItems_Products_ProductId",
            table: "CartItems",
            column: "ProductId",
            principalTable: "Products",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_Products_ProductId",
            table: "OrderItems",
            column: "ProductId",
            principalTable: "Products",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}

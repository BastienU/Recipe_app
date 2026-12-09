using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecipeApp.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddShoppingQuantity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Quantity",
                table: "ShoppingItems",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ShoppingItems_Quantity",
                table: "ShoppingItems",
                sql: "\"Quantity\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ShoppingItems_Quantity",
                table: "ShoppingItems");

            migrationBuilder.DropColumn(
                name: "Quantity",
                table: "ShoppingItems");
        }
    }
}

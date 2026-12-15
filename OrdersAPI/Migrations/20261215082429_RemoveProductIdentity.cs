using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrdersAPI.Migrations
{
    /// <summary>
    /// Rebuilds the product read model without an IDENTITY column: product identifiers are
    /// assigned by the Products service, not by this database. SQL Server cannot remove the
    /// IDENTITY property with ALTER COLUMN, so the table is recreated and its rows copied.
    /// </summary>
    public partial class RemoveProductIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_ProductId",
                table: "Products");

            migrationBuilder.Sql("""
                CREATE TABLE [Products_Temp] (
                    [ProductId] int NOT NULL,
                    [Name] nvarchar(200) NOT NULL,
                    [StockQuantity] int NOT NULL,
                    [Price] decimal(18,2) NOT NULL,
                    CONSTRAINT [PK_Products_Temp] PRIMARY KEY ([ProductId])
                );

                INSERT INTO [Products_Temp] ([ProductId], [Name], [StockQuantity], [Price])
                    SELECT [ProductId], [Name], [StockQuantity], [Price] FROM [Products];

                DROP TABLE [Products];

                EXEC sp_rename N'[Products_Temp]', N'Products';
                EXEC sp_rename N'[PK_Products_Temp]', N'PK_Products', N'OBJECT';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE TABLE [Products_Temp] (
                    [ProductId] int NOT NULL IDENTITY(1,1),
                    [Name] nvarchar(200) NOT NULL,
                    [StockQuantity] int NOT NULL,
                    [Price] decimal(18,2) NOT NULL,
                    CONSTRAINT [PK_Products_Temp] PRIMARY KEY ([ProductId])
                );

                SET IDENTITY_INSERT [Products_Temp] ON;
                INSERT INTO [Products_Temp] ([ProductId], [Name], [StockQuantity], [Price])
                    SELECT [ProductId], [Name], [StockQuantity], [Price] FROM [Products];
                SET IDENTITY_INSERT [Products_Temp] OFF;

                DROP TABLE [Products];

                EXEC sp_rename N'[Products_Temp]', N'Products';
                EXEC sp_rename N'[PK_Products_Temp]', N'PK_Products', N'OBJECT';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Products_ProductId",
                table: "Products",
                column: "ProductId",
                unique: true);
        }
    }
}

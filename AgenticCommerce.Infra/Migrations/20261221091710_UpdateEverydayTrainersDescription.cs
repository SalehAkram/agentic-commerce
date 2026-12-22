using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenticCommerce.Infra.Migrations
{
    /// <inheritdoc />
    public partial class UpdateEverydayTrainersDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [dbo].[Products]
                SET [Description] = N'Lightweight casual shoes for everyday wear.'
                WHERE [Name] = N'Everyday Trainers'
                  AND [Description] = N'Lightweight trainers for everyday wear.';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [dbo].[Products]
                SET [Description] = N'Lightweight trainers for everyday wear.'
                WHERE [Name] = N'Everyday Trainers'
                  AND [Description] = N'Lightweight casual shoes for everyday wear.';
                """);
        }
    }
}

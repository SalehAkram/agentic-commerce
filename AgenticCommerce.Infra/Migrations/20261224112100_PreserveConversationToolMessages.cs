using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AgenticCommerce.Infra.Migrations
{
    /// <inheritdoc />
    public partial class PreserveConversationToolMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ConversationMessages_Role",
                table: "ConversationMessages");

            migrationBuilder.AddColumn<string>(
                name: "Thinking",
                table: "ConversationMessages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ToolCallsJson",
                table: "ConversationMessages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ToolName",
                table: "ConversationMessages",
                type: "varchar(100)",
                unicode: false,
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ConversationMessages_Role",
                table: "ConversationMessages",
                sql: "[Role] IN ('user', 'assistant', 'tool')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ConversationMessages_Role",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "Thinking",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "ToolCallsJson",
                table: "ConversationMessages");

            migrationBuilder.DropColumn(
                name: "ToolName",
                table: "ConversationMessages");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ConversationMessages_Role",
                table: "ConversationMessages",
                sql: "[Role] IN ('user', 'assistant')");
        }
    }
}

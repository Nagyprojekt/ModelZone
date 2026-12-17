using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LegoMakettApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class SwitchUserLoginToEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_UserName",
                table: "Users");

            migrationBuilder.RenameColumn(
                name: "UserName",
                table: "Users",
                newName: "LegacyUserName");

            migrationBuilder.AlterColumn<string>(
                name: "LegacyUserName",
                table: "Users",
                type: "TEXT",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 64,
                oldNullable: false,
                oldCollation: "NOCASE");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Users",
                type: "TEXT",
                maxLength: 254,
                nullable: true,
                collation: "NOCASE");

            migrationBuilder.Sql(
                """
                UPDATE Users
                SET Email = LegacyUserName, LegacyUserName = NULL
                WHERE LegacyUserName IS NOT NULL
                  AND instr(LegacyUserName, '@') > 1
                  AND instr(substr(LegacyUserName, instr(LegacyUserName, '@') + 1), '.') > 1
                  AND substr(LegacyUserName, -1) <> '.';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true,
                filter: "\"Email\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE Users SET LegacyUserName = Email WHERE Email IS NOT NULL;");

            migrationBuilder.DropIndex(
                name: "IX_Users_Email",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Users");

            migrationBuilder.AlterColumn<string>(
                name: "LegacyUserName",
                table: "Users",
                type: "TEXT",
                maxLength: 64,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.RenameColumn(
                name: "LegacyUserName",
                table: "Users",
                newName: "UserName");

            migrationBuilder.CreateIndex(
                name: "IX_Users_UserName",
                table: "Users",
                column: "UserName",
                unique: true);
        }
    }
}

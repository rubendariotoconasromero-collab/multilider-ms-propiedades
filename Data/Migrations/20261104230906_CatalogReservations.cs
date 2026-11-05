using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MSMultilider.Propiedades.Data.Migrations
{
    /// <inheritdoc />
    public partial class CatalogReservations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE propiedades SET Estado=CASE LOWER(LTRIM(RTRIM(Estado))) WHEN 'disponible' THEN 'Disponible' WHEN 'reservado' THEN 'Reservado' WHEN 'vendido' THEN 'Vendido' ELSE Estado END");
            migrationBuilder.DropForeignKey(
                name: "FK_propiedades_ubicaciones_ubicacion_id",
                table: "propiedades");

            migrationBuilder.DropIndex(
                name: "IX_imagenes_propiedades_propiedad_id",
                table: "imagenes_propiedades");

            migrationBuilder.AlterColumn<string>(
                name: "Ci",
                table: "propietarios",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Codigo",
                table: "propiedades",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "UltimoFence",
                table: "propiedades",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "propiedades",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<string>(
                name: "ContentHash",
                table: "imagenes_propiedades",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "imagenes_propiedades",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PublicId",
                table: "imagenes_propiedades",
                type: "uniqueidentifier",
                nullable: false,
                defaultValueSql: "NEWID()");

            migrationBuilder.AddColumn<bool>(
                name: "Publicada",
                table: "imagenes_propiedades",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<long>(
                name: "Size",
                table: "imagenes_propiedades",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "StorageKey",
                table: "imagenes_propiedades",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "caracteristicas",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateTable(
                name: "catalog_commands",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Owner = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RequiredPermission = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CommandId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Result = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ETag = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_commands", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "catalog_media_cleanup",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_media_cleanup", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "catalog_mutex",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_mutex", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "catalog_reservas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PropiedadId = table.Column<int>(type: "int", nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ActorIssuer = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ActorSubject = table.Column<string>(type: "nvarchar(191)", maxLength: 191, nullable: false),
                    FencingToken = table.Column<long>(type: "bigint", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Vigente = table.Column<bool>(type: "bit", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PrecioVenta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    PriceVersion = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_catalog_reservas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_catalog_reservas_propiedades_PropiedadId",
                        column: x => x.PropiedadId,
                        principalTable: "propiedades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "catalog_mutex",
                columns: new[] { "id", "Codigo" },
                values: new object[] { 1, 0L });

            migrationBuilder.CreateIndex(
                name: "IX_propietarios_Ci",
                table: "propietarios",
                column: "Ci",
                unique: true,
                filter: "[Ci] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_propiedades_Codigo",
                table: "propiedades",
                column: "Codigo",
                unique: true,
                filter: "[Codigo] IS NOT NULL");

            migrationBuilder.Sql("UPDATE i SET es_principal=1 FROM imagenes_propiedades i WHERE i.Id=(SELECT MIN(j.Id) FROM imagenes_propiedades j WHERE j.propiedad_id=i.propiedad_id) AND NOT EXISTS(SELECT 1 FROM imagenes_propiedades k WHERE k.propiedad_id=i.propiedad_id AND k.es_principal=1)");

            migrationBuilder.CreateIndex(
                name: "IX_imagenes_propiedades_propiedad_id",
                table: "imagenes_propiedades",
                column: "propiedad_id",
                unique: true,
                filter: "[es_principal] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_imagenes_propiedades_PublicId",
                table: "imagenes_propiedades",
                column: "PublicId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_caracteristicas_Nombre",
                table: "caracteristicas",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_catalog_commands_Owner_CommandId",
                table: "catalog_commands",
                columns: new[] { "Owner", "CommandId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_catalog_reservas_Estado_ExpiresAt",
                table: "catalog_reservas",
                columns: new[] { "Estado", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_catalog_reservas_Origin_OperationId",
                table: "catalog_reservas",
                columns: new[] { "Origin", "OperationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_catalog_reservas_PropiedadId",
                table: "catalog_reservas",
                column: "PropiedadId",
                unique: true,
                filter: "[Vigente] = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_propiedades_ubicaciones_ubicacion_id",
                table: "propiedades",
                column: "ubicacion_id",
                principalTable: "ubicaciones",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_propiedades_ubicaciones_ubicacion_id",
                table: "propiedades");

            migrationBuilder.DropTable(
                name: "catalog_commands");

            migrationBuilder.DropTable(
                name: "catalog_media_cleanup");

            migrationBuilder.DropTable(
                name: "catalog_mutex");

            migrationBuilder.DropTable(
                name: "catalog_reservas");

            migrationBuilder.DropIndex(
                name: "IX_propietarios_Ci",
                table: "propietarios");

            migrationBuilder.DropIndex(
                name: "IX_propiedades_Codigo",
                table: "propiedades");

            migrationBuilder.DropIndex(
                name: "IX_imagenes_propiedades_propiedad_id",
                table: "imagenes_propiedades");

            migrationBuilder.DropIndex(
                name: "IX_imagenes_propiedades_PublicId",
                table: "imagenes_propiedades");

            migrationBuilder.DropIndex(
                name: "IX_caracteristicas_Nombre",
                table: "caracteristicas");

            migrationBuilder.DropColumn(
                name: "UltimoFence",
                table: "propiedades");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "propiedades");

            migrationBuilder.DropColumn(
                name: "ContentHash",
                table: "imagenes_propiedades");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "imagenes_propiedades");

            migrationBuilder.DropColumn(
                name: "PublicId",
                table: "imagenes_propiedades");

            migrationBuilder.DropColumn(
                name: "Publicada",
                table: "imagenes_propiedades");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "imagenes_propiedades");

            migrationBuilder.DropColumn(
                name: "StorageKey",
                table: "imagenes_propiedades");

            migrationBuilder.AlterColumn<string>(
                name: "Ci",
                table: "propietarios",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Codigo",
                table: "propiedades",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "caracteristicas",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);

            migrationBuilder.CreateIndex(
                name: "IX_imagenes_propiedades_propiedad_id",
                table: "imagenes_propiedades",
                column: "propiedad_id");

            migrationBuilder.AddForeignKey(
                name: "FK_propiedades_ubicaciones_ubicacion_id",
                table: "propiedades",
                column: "ubicacion_id",
                principalTable: "ubicaciones",
                principalColumn: "Id");
        }
    }
}

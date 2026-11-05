using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MSMultilider.Propiedades.Data.Migrations
{
    /// <inheritdoc />
    public partial class CatalogBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "caracteristicas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_caracteristicas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ciudades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Departamento = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ciudades", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "propietarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tipo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Ci = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    lugar_expedicion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    nombre_completo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nombre_empresa = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Nit = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_propietarios", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ubicaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Referencia = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    url_maps = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Longitud = table.Column<double>(type: "float", nullable: true),
                    Latitud = table.Column<double>(type: "float", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ubicaciones", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "distritos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ciudad_id = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Estado = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_distritos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_distritos_ciudades_ciudad_id",
                        column: x => x.ciudad_id,
                        principalTable: "ciudades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sectores_urbanos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    distrito_id = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Uv = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Manzano = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sectores_urbanos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sectores_urbanos_distritos_distrito_id",
                        column: x => x.distrito_id,
                        principalTable: "distritos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propiedades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    sector_urbano_id = table.Column<int>(type: "int", nullable: false),
                    ubicacion_id = table.Column<int>(type: "int", nullable: true),
                    Codigo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    precio_venta = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    superficie_m2 = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    superficie_construida_m2 = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    frente_mts = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    fondo_mts = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    Habitaciones = table.Column<int>(type: "int", nullable: true),
                    Banos = table.Column<int>(type: "int", nullable: true),
                    es_esquina = table.Column<bool>(type: "bit", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    nro_lote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    colinda_norte = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    colinda_sur = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    colinda_este = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    colinda_oeste = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    es_destacado = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_propiedades", x => x.Id);
                    table.ForeignKey(
                        name: "FK_propiedades_sectores_urbanos_sector_urbano_id",
                        column: x => x.sector_urbano_id,
                        principalTable: "sectores_urbanos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_propiedades_ubicaciones_ubicacion_id",
                        column: x => x.ubicacion_id,
                        principalTable: "ubicaciones",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "caracteristica_propiedad",
                columns: table => new
                {
                    caracteristicas_id = table.Column<int>(type: "int", nullable: false),
                    propiedades_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_caracteristica_propiedad", x => new { x.caracteristicas_id, x.propiedades_id });
                    table.ForeignKey(
                        name: "FK_caracteristica_propiedad_caracteristicas_caracteristicas_id",
                        column: x => x.caracteristicas_id,
                        principalTable: "caracteristicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_caracteristica_propiedad_propiedades_propiedades_id",
                        column: x => x.propiedades_id,
                        principalTable: "propiedades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "imagenes_propiedades",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    propiedad_id = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    es_principal = table.Column<bool>(type: "bit", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_imagenes_propiedades", x => x.Id);
                    table.ForeignKey(
                        name: "FK_imagenes_propiedades_propiedades_propiedad_id",
                        column: x => x.propiedad_id,
                        principalTable: "propiedades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propiedad_propietario",
                columns: table => new
                {
                    propiedades_id = table.Column<int>(type: "int", nullable: false),
                    propietarios_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_propiedad_propietario", x => new { x.propiedades_id, x.propietarios_id });
                    table.ForeignKey(
                        name: "FK_propiedad_propietario_propiedades_propiedades_id",
                        column: x => x.propiedades_id,
                        principalTable: "propiedades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_propiedad_propietario_propietarios_propietarios_id",
                        column: x => x.propietarios_id,
                        principalTable: "propietarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_caracteristica_propiedad_propiedades_id",
                table: "caracteristica_propiedad",
                column: "propiedades_id");

            migrationBuilder.CreateIndex(
                name: "IX_distritos_ciudad_id",
                table: "distritos",
                column: "ciudad_id");

            migrationBuilder.CreateIndex(
                name: "IX_imagenes_propiedades_propiedad_id",
                table: "imagenes_propiedades",
                column: "propiedad_id");

            migrationBuilder.CreateIndex(
                name: "IX_propiedad_propietario_propietarios_id",
                table: "propiedad_propietario",
                column: "propietarios_id");

            migrationBuilder.CreateIndex(
                name: "IX_propiedades_sector_urbano_id",
                table: "propiedades",
                column: "sector_urbano_id");

            migrationBuilder.CreateIndex(
                name: "IX_propiedades_ubicacion_id",
                table: "propiedades",
                column: "ubicacion_id",
                unique: true,
                filter: "[ubicacion_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_sectores_urbanos_distrito_id",
                table: "sectores_urbanos",
                column: "distrito_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "caracteristica_propiedad");

            migrationBuilder.DropTable(
                name: "imagenes_propiedades");

            migrationBuilder.DropTable(
                name: "propiedad_propietario");

            migrationBuilder.DropTable(
                name: "caracteristicas");

            migrationBuilder.DropTable(
                name: "propiedades");

            migrationBuilder.DropTable(
                name: "propietarios");

            migrationBuilder.DropTable(
                name: "sectores_urbanos");

            migrationBuilder.DropTable(
                name: "ubicaciones");

            migrationBuilder.DropTable(
                name: "distritos");

            migrationBuilder.DropTable(
                name: "ciudades");
        }
    }
}

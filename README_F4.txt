FASE 4 — CATÁLOGO Y RESERVAS

No se migra ni siembra al iniciar HTTP. En una base nueva VACÍA ya creada o copia
revisada: dotnet MSMultilider.Propiedades.dll --migrate-catalog
El preflight adopta solo el esquema F3 exacto dbo, sin deduplicar ni truncar datos.

Fotos antiguas: --import-media con Catalog__LegacyRoot y Catalog__LegacyManifest.
Manifiesto JSON: {database,images:[{id,path,sha256}]}. Toda ruta es relativa al origen.
Comprueba base, cobertura, contenido y checksum; una reejecución no duplica archivos.
Catalog__StorageRoot debe estar fuera de la release en Production.

Reservas: HTTPS + certificado Comercial permitido Y JWT vigente con acceso_ventas.
El navegador no recibe certificados. No publicar /internal, /uploads ni wwwroot
como alias estáticos. Solo los endpoints de catálogo sirven fotografías.

Mantenimiento explícito, UTC, sin JWT de usuarios:
Catalog__MaintenanceEnabled=true ejecuta expiración/limpieza cada minuto.
Alternativa con el MISMO entorno privado:
  dotnet MSMultilider.Propiedades.dll --expire-reservations
  dotnet MSMultilider.Propiedades.dll --cleanup-media
TTL 15 minutos, rango 1..60. Confirmada no expira. No purgar comandos ni reservas.

Pruebas SQL Server aisladas:
  $env:MULTILIDER_SQLSERVER_TESTS='1'
  dotnet test tests/MSMultilider.Propiedades.Tests/MSMultilider.Propiedades.Tests.csproj
El csproj web solo no ejecuta esa suite. Sus fixtures usan bases nuevas con GUID.

Plantillas sin instalar: deploy/.
Contratos y guía completa: multilider-docs/contratos/CATALOGO_V2.txt,
multilider-docs/contratos/RESERVAS_V1.txt y operacion/CATALOGO_RESERVAS_F4.txt.
Este trabajo no modifica el VPS ni activa la coordinación comercial/financiera F5.

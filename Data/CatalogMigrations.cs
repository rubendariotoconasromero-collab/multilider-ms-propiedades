using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using MSMultilider.Propiedades.Data.Migrations;

namespace MSMultilider.Propiedades.Data;

// Explicit operator command only. HTTP startup never adopts, migrates or seeds.
public static class CatalogMigrations
{
    private static string Normalize(string? value)=>new string((value??"").Where(c=>!char.IsWhiteSpace(c)&&c!='['&&c!=']'&&c!='('&&c!=')').ToArray()).ToUpperInvariant();
    private static void Parameter(System.Data.Common.DbCommand command,string name,object value){var p=command.CreateParameter();p.ParameterName=name;p.Value=value;command.Parameters.Add(p);}
    public static async Task Apply(ContextDatabase db, CancellationToken ct = default)
    {
        if (!db.Database.IsSqlServer()) throw new InvalidOperationException("Catalog migrations require SQL Server.");
        var connection = db.Database.GetDbConnection();
        await connection.OpenAsync(ct);
        var tables = new HashSet<string>(StringComparer.Ordinal);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sys.tables WHERE is_ms_shipped=0";
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct)) tables.Add(reader.GetString(0));
        }
        await using(var schema=connection.CreateCommand()) {
            schema.CommandText="SELECT CASE WHEN SCHEMA_NAME()<>'dbo' THEN 1 ELSE (SELECT COUNT(*) FROM sys.tables t JOIN sys.schemas s ON s.schema_id=t.schema_id WHERE t.is_ms_shipped=0 AND s.name<>'dbo') END";
            if(Convert.ToInt32(await schema.ExecuteScalarAsync(ct))!=0)throw new InvalidOperationException("Only a reviewed dbo catalog schema can be migrated.");
        }
        var migrations = db.Database.GetMigrations().ToArray();
        var applied = tables.Contains("__EFMigrationsHistory") ? (await db.Database.GetAppliedMigrationsAsync(ct)).ToArray() : [];
        if (applied.Except(migrations).Any()) throw new InvalidOperationException("Migration history belongs to another or newer application. Stop and inspect the backup.");
        var baseline = new CatalogBaseline().TargetModel;
        var expected = db.GetService<Microsoft.EntityFrameworkCore.Infrastructure.IModelRuntimeInitializer>().Initialize(baseline, designTime: true).GetRelationalModel();
        var core = expected.Tables.Select(x => x.Name).ToHashSet(StringComparer.Ordinal);
        var found = core.Count(tables.Contains);
        if (found == 0 && tables.Except(["__EFMigrationsHistory"]).Any())
            throw new InvalidOperationException("The database is not an empty catalog database.");
        if (found != 0 && found != core.Count) throw new InvalidOperationException("Partial catalog schema. Restore/inspect it before any migration.");
        if (applied.Length == 0 && found > 0)
        {
            if (tables.Except(core).Except(["__EFMigrationsHistory"]).Any()) throw new InvalidOperationException("Unexpected tables; baseline adoption requires a reviewed schema.");
            foreach (var table in expected.Tables)
            {
                var actual = new Dictionary<string, (string Type, bool Nullable)>(StringComparer.Ordinal);
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT c.name, t.name + CASE WHEN t.name IN ('nvarchar','varchar','varbinary') THEN '('+ CASE WHEN c.max_length=-1 THEN 'max' ELSE CONVERT(varchar(10),c.max_length/CASE WHEN t.name='nvarchar' THEN 2 ELSE 1 END) END + ')' WHEN t.name IN ('decimal','numeric') THEN '('+CONVERT(varchar(10),c.precision)+','+CONVERT(varchar(10),c.scale)+')' ELSE '' END,c.is_nullable FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(@table)";
                var param = command.CreateParameter(); param.ParameterName = "@table"; param.Value = table.Name; command.Parameters.Add(param);
                await using (var reader = await command.ExecuteReaderAsync(ct))
                    while (await reader.ReadAsync(ct)) actual.Add(reader.GetString(0), (reader.GetString(1), reader.GetBoolean(2)));
                if (actual.Count != table.Columns.Count() || table.Columns.Any(c => !actual.TryGetValue(c.Name, out var v) || v.Nullable != c.IsNullable || !string.Equals(v.Type, c.StoreType, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException($"Baseline mismatch in {table.Name}; no schema was adopted.");
                await using(var shape=connection.CreateCommand()) {
                    shape.CommandText="SELECT (SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(@table)),(SELECT COUNT(*) FROM sys.indexes WHERE object_id=OBJECT_ID(@table) AND is_primary_key=0 AND name IS NOT NULL),(SELECT COUNT(*) FROM sys.columns c JOIN sys.types t ON c.user_type_id=t.user_type_id WHERE c.object_id=OBJECT_ID(@table) AND (c.is_computed=1 OR (t.name='datetime2' AND c.scale<>7)))";Parameter(shape,"@table",table.Name);
                    await using var reader=await shape.ExecuteReaderAsync(ct);await reader.ReadAsync(ct);
                    if(reader.GetInt32(0)!=table.ForeignKeyConstraints.Count()||reader.GetInt32(1)!=table.Indexes.Count()||reader.GetInt32(2)!=0)throw new InvalidOperationException("Baseline has additional or incompatible constraints/columns; no adoption.");
                }
                foreach (var index in table.Indexes) {
                    await using var check = connection.CreateCommand();
                    check.CommandText = "SELECT i.is_unique, i.filter_definition, STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP (ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id AND ic.key_ordinal>0 JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@table) AND i.name=@name GROUP BY i.is_unique,i.filter_definition";
                    Parameter(check,"@table",table.Name); Parameter(check,"@name",index.Name);
                    await using var reader=await check.ExecuteReaderAsync(ct);
                    if(!await reader.ReadAsync(ct) || reader.GetBoolean(0)!=index.IsUnique || Normalize(reader.IsDBNull(1)?null:reader.GetString(1))!=Normalize(index.Filter) || reader.GetString(2)!=string.Join(',',index.Columns.Select(c=>c.Name))) throw new InvalidOperationException("Baseline index definition differs; no adoption.");
                }
                foreach(var fk in table.ForeignKeyConstraints) {
                    await using var check=connection.CreateCommand();
                    check.CommandText="SELECT OBJECT_NAME(f.referenced_object_id),f.delete_referential_action_desc,f.is_disabled,f.is_not_trusted,STRING_AGG(CONVERT(nvarchar(max),pc.name),',') WITHIN GROUP (ORDER BY fc.constraint_column_id),STRING_AGG(CONVERT(nvarchar(max),rc.name),',') WITHIN GROUP (ORDER BY fc.constraint_column_id) FROM sys.foreign_keys f JOIN sys.foreign_key_columns fc ON fc.constraint_object_id=f.object_id JOIN sys.columns pc ON pc.object_id=f.parent_object_id AND pc.column_id=fc.parent_column_id JOIN sys.columns rc ON rc.object_id=f.referenced_object_id AND rc.column_id=fc.referenced_column_id WHERE f.parent_object_id=OBJECT_ID(@table) AND f.name=@name GROUP BY f.referenced_object_id,f.delete_referential_action_desc,f.is_disabled,f.is_not_trusted";
                    Parameter(check,"@table",table.Name);Parameter(check,"@name",fk.Name);
                    await using var reader=await check.ExecuteReaderAsync(ct);
                    var action=fk.OnDeleteAction.ToString() switch {"NoAction"=>"NO_ACTION","SetNull"=>"SET_NULL","SetDefault"=>"SET_DEFAULT",var x=>x.ToUpperInvariant()};
                    if(!await reader.ReadAsync(ct)||reader.GetString(0)!=fk.PrincipalTable.Name||reader.GetString(1)!=action||reader.GetBoolean(2)||reader.GetBoolean(3)||reader.GetString(4)!=string.Join(',',fk.Columns.Select(c=>c.Name))||reader.GetString(5)!=string.Join(',',fk.PrincipalColumns.Select(c=>c.Name)))throw new InvalidOperationException("Baseline foreign key definition differs; no adoption.");
                }
                if(table.PrimaryKey is { } pk) {
                    await using var check=connection.CreateCommand();
                    check.CommandText="SELECT STRING_AGG(CONVERT(nvarchar(max),c.name),',') WITHIN GROUP (ORDER BY ic.key_ordinal) FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id WHERE i.object_id=OBJECT_ID(@table) AND i.is_primary_key=1";
                    Parameter(check,"@table",table.Name);
                    if(Convert.ToString(await check.ExecuteScalarAsync(ct))!=string.Join(',',pk.Columns.Select(c=>c.Name)))throw new InvalidOperationException("Baseline primary key differs; no adoption.");
                }
                if(table.Columns.Any(c=>c.Name=="Id")) {
                    await using var check=connection.CreateCommand();check.CommandText="SELECT COLUMNPROPERTY(OBJECT_ID(@table),'Id','IsIdentity')";Parameter(check,"@table",table.Name);
                    if(Convert.ToInt32(await check.ExecuteScalarAsync(ct))!=1)throw new InvalidOperationException("Baseline identity differs; no adoption.");
                }
            }
        }
        if (found > 0 && !applied.Contains(migrations.Last()))
        {
            foreach (var sql in new[]
            {
                "SELECT COUNT(*) FROM propietarios WHERE DATALENGTH(Ci)>100",
                "SELECT COUNT(*) FROM propiedades WHERE DATALENGTH(Codigo)>200",
                "SELECT COUNT(*) FROM caracteristicas WHERE DATALENGTH(Nombre)>510",
                "SELECT COUNT(*) FROM (SELECT Ci FROM propietarios WHERE Ci IS NOT NULL GROUP BY Ci HAVING COUNT(*)>1) d",
                "SELECT COUNT(*) FROM (SELECT Codigo FROM propiedades WHERE Codigo IS NOT NULL GROUP BY Codigo HAVING COUNT(*)>1) d",
                "SELECT COUNT(*) FROM (SELECT Nombre FROM caracteristicas GROUP BY Nombre HAVING COUNT(*)>1) d",
                "SELECT COUNT(*) FROM (SELECT propiedad_id FROM imagenes_propiedades WHERE es_principal=1 GROUP BY propiedad_id HAVING COUNT(*)>1) d"
            })
            {
                await using var command = connection.CreateCommand(); command.CommandText = sql;
                if (Convert.ToInt32(await command.ExecuteScalarAsync(ct)) != 0) throw new InvalidOperationException("Catalog data conflicts with new constraints. Reconcile a private copy; no automatic truncation or deduplication.");
            }
        }
        if (applied.Length == 0 && found > 0)
        {
            await using var transaction = await connection.BeginTransactionAsync(ct);
            await using var command = connection.CreateCommand(); command.Transaction = transaction;
            command.CommandText = "IF OBJECT_ID('__EFMigrationsHistory') IS NULL CREATE TABLE __EFMigrationsHistory(MigrationId nvarchar(150) NOT NULL PRIMARY KEY,ProductVersion nvarchar(32) NOT NULL); INSERT INTO __EFMigrationsHistory VALUES(@id,'8.0.33')";
            var p = command.CreateParameter(); p.ParameterName = "@id"; p.Value = migrations.First(); command.Parameters.Add(p);
            await command.ExecuteNonQueryAsync(ct); await transaction.CommitAsync(ct);
        }
        await connection.CloseAsync();
        await db.Database.MigrateAsync(ct);
    }
}

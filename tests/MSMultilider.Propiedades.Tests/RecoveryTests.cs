using MSMultilider.Propiedades.Services;
using static MSMultilider.Propiedades.Tests.SqlCatalogTests;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MSMultilider.Propiedades.Data;
using MSMultilider.Propiedades.Models;
using Xunit;
namespace MSMultilider.Propiedades.Tests;
public sealed class RecoveryTests {
    [SqlCatalogFact]public async Task PrivateSqlAndMediaSnapshotRestoreKeepsIdentityAndReceipts() {
        await using var factory=new SqlCatalogFactory();using var client=await factory.Client();
        var p=await Body(await client.GetAsync("/api/propiedades/1"));var operation=Guid.NewGuid();
        var reservation=await Body(await Send(client,"POST","/internal/catalogo/v1/propiedades/1/reservas",new ReserveRequest(operation,Guid.NewGuid(),p.GetProperty("version").GetString()!)));
        await Body(await Send(client,"POST","/internal/catalogo/v1/reservas/"+reservation.GetProperty("reserva_id").GetString()+"/confirmar",new ReservationRequest(operation,Guid.NewGuid(),reservation.GetProperty("fencing_token").GetInt64(),reservation.GetProperty("price_version").GetString())));
        var recoveredName="multilider_catalog_f4_test_"+Guid.NewGuid().ToString("N");
        var snapshotRoot=Path.Combine(factory.Storage,"sql-snapshot");Directory.CreateDirectory(snapshotRoot);
        var backup=Path.Combine(snapshotRoot,"fixture.bak");var copy=Path.Combine(snapshotRoot,"photo.png");
        Directory.CreateDirectory(Path.Combine(factory.Storage,"objects"));
        var source=Path.Combine(factory.Storage,"objects",Guid.NewGuid().ToString("N")+".png");
        var bytes=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=");await File.WriteAllBytesAsync(source,bytes);File.Copy(source,copy);
        var hash=Convert.ToHexString(SHA256.HashData(bytes));var command=Guid.NewGuid();Guid publicId=Guid.NewGuid();
        var targetConnection=new SqlConnectionStringBuilder(factory.Connection){InitialCatalog=recoveredName}.ConnectionString;
        await using var restored=new ContextDatabase(new DbContextOptionsBuilder<ContextDatabase>().UseSqlServer(targetConnection).Options);
        try {
            await factory.WithDb(async db=>{
                db.ImagenesPropiedades.Add(new(){PropiedadId=1,PublicId=publicId,Url="/ignored",StorageKey="objects/"+Path.GetFileName(source),ContentHash=hash,ContentType="image/png",Size=bytes.Length,EsPrincipal=true});
                db.CatalogCommands.Add(new(){Key="recovery-test",Owner="fixture",CommandId=command,RequestHash="fixture-hash",Result="{}",Status=201,RequiredPermission="acceso_propiedades"});await db.SaveChangesAsync();
                await db.Database.OpenConnectionAsync();var connection=(SqlConnection)db.Database.GetDbConnection();
                if(OperatingSystem.IsWindows()) {
                    await using var who=connection.CreateCommand();who.CommandText="SELECT TOP(1) service_account FROM sys.dm_server_services WHERE filename LIKE '%sqlservr.exe%'";
                    var account=(string)(await who.ExecuteScalarAsync())!;
                    var directory=new DirectoryInfo(snapshotRoot);var acl=directory.GetAccessControl();
                    acl.AddAccessRule(new FileSystemAccessRule(new NTAccount(account),FileSystemRights.Modify,InheritanceFlags.ContainerInherit|InheritanceFlags.ObjectInherit,PropagationFlags.None,AccessControlType.Allow));directory.SetAccessControl(acl);
                }
                await using var sql=connection.CreateCommand();sql.CommandTimeout=30;
                sql.CommandText=$"BACKUP DATABASE [{factory.DatabaseName}] TO DISK=@file WITH COPY_ONLY,INIT,CHECKSUM";sql.Parameters.AddWithValue("@file",backup);await sql.ExecuteNonQueryAsync();
                (await db.Propiedades.FindAsync(1))!.PrecioVenta=999;await db.SaveChangesAsync();File.Delete(source);
            });
            await using(var master=new SqlConnection(new SqlConnectionStringBuilder(factory.Connection){InitialCatalog="master"}.ConnectionString)) {
                await master.OpenAsync();string data="",log="";
                await using(var files=master.CreateCommand()){files.CommandText="RESTORE FILELISTONLY FROM DISK=@file";files.Parameters.AddWithValue("@file",backup);await using var reader=await files.ExecuteReaderAsync();while(await reader.ReadAsync()){if(reader.GetString(2)=="D")data=reader.GetString(0);if(reader.GetString(2)=="L")log=reader.GetString(0);}}
                Assert.NotEmpty(data);Assert.NotEmpty(log);
                await using var restore=master.CreateCommand();restore.CommandTimeout=30;restore.CommandText=$"RESTORE DATABASE [{recoveredName}] FROM DISK=@file WITH MOVE @data TO @dataPath,MOVE @log TO @logPath,CHECKSUM";
                restore.Parameters.AddWithValue("@file",backup);restore.Parameters.AddWithValue("@data",data);restore.Parameters.AddWithValue("@log",log);restore.Parameters.AddWithValue("@dataPath",Path.Combine(snapshotRoot,"recovered.mdf"));restore.Parameters.AddWithValue("@logPath",Path.Combine(snapshotRoot,"recovered.ldf"));await restore.ExecuteNonQueryAsync();
            }
            Assert.Equal(10000,(await restored.Propiedades.SingleAsync()).PrecioVenta);Assert.Equal("LEGACY-F4",(await restored.Propiedades.SingleAsync()).Codigo);
            var durable=await restored.CatalogReservations.SingleAsync();Assert.Equal("Confirmada",durable.Estado);Assert.True(durable.Vigente);Assert.Equal(operation,durable.OperationId);
            var image=await restored.ImagenesPropiedades.SingleAsync();Assert.Equal(publicId,image.PublicId);Assert.Equal(hash,image.ContentHash);Assert.Equal(command,(await restored.CatalogCommands.SingleAsync(x=>x.CommandId==command)).CommandId);
            var recoveredPhoto=Path.Combine(factory.Storage,"objects",Path.GetFileName(image.StorageKey!));File.Copy(copy,recoveredPhoto);
            Assert.Equal(image.ContentHash,Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(recoveredPhoto))));Assert.Equal(3,(await restored.Database.GetAppliedMigrationsAsync()).Count());
        } finally {
            const string prefix="multilider_catalog_f4_test_";if(!recoveredName.StartsWith(prefix,StringComparison.Ordinal)||!Guid.TryParseExact(recoveredName[prefix.Length..],"N",out _))throw new InvalidOperationException("Unsafe restore cleanup.");
            await restored.Database.EnsureDeletedAsync();
        }
    }
}

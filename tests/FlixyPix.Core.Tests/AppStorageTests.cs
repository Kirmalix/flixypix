using FlixyPix.Core;
using Xunit;
namespace FlixyPix.Core.Tests;
public sealed class AppStorageTests : IDisposable
{
 private readonly string root = Path.Combine(Path.GetTempPath(), "storage-tests-" + Guid.NewGuid().ToString("N"));
 public AppStorageTests() => Directory.CreateDirectory(root);
 public void Dispose() => Directory.Delete(root,true);
 [Fact] public void MarkerDefaultsToPortableButStoredChoiceAndExplicitModeWin()
 {
  var profile = Path.Combine(root,"profile");
  Assert.Equal(StorageMode.Profile,AppStoragePaths.Resolve(root,profile).Mode);
  File.WriteAllText(Path.Combine(root,"portable.flag"),"");
  var paths = AppStoragePaths.Resolve(root,profile);
  Assert.Equal(Path.Combine(root,"Data"), paths.Root);
  paths.RememberMode(StorageMode.Profile);
  Assert.Equal(profile,AppStoragePaths.Resolve(root,profile).Root);
  Assert.Equal(StorageMode.Portable,AppStoragePaths.Resolve(root,profile,StorageMode.Portable).Mode);
 }
 [Fact] public void InvalidSelectionFailsInsteadOfSilentlyOpeningAnotherDataSet()
 {
  File.WriteAllText(Path.Combine(root,"storage-mode.json"),"{\"mode\":\"unknown\"}");
  Assert.Throws<InvalidDataException>(()=>AppStoragePaths.Resolve(root,Path.Combine(root,"profile")));
  Assert.Equal(StorageMode.Profile,AppStoragePaths.Resolve(root,root,StorageMode.Profile).Mode);
 }

 [Fact] public void PortableDriveChangeRemapsVersionsAndFoldersButKeepsOtherDrives()
 {
  using var catalog = new CatalogRepository(Path.Combine(root,"catalog.db"));
  var id = Guid.NewGuid();
  catalog.Upsert(new MediaItem { Id=id, Path=@"E:\Media\film.mp4", ThumbnailPath=@"E:\App\Data\thumb.jpg", SubtitlePath=@"E:\Media\film.srt",
   Files=[new MediaFile {Path=@"E:\Media\film-hd.mp4"}], Extra=new() {{"migration.originalPath",@"E:\Original\film.mp4"}} });
  var external=Guid.NewGuid(); catalog.Upsert(new MediaItem {Id=external,Path=@"Z:\External\other.mp4"});
  catalog.SaveLibraryFolders([new LibraryFolder {Path=@"E:\Media",IgnoredPaths=[@"E:\Media\ignored.mp4"]}]);
  catalog.PreparePortableLocation(@"E:\App",true);
  catalog.PreparePortableLocation(@"F:\App",true);
  var item = catalog.GetMedia(id)!;
  Assert.Equal(@"F:\Media\film.mp4",item.Path);
  Assert.Equal(@"F:\Media\film-hd.mp4",item.Files[0].Path);
  Assert.Equal(@"F:\Media\film.srt",item.SubtitlePath);
  Assert.Equal(@"F:\App\Data\thumb.jpg",item.ThumbnailPath);
  Assert.Equal(@"E:\Original\film.mp4",item.Extra["migration.originalPath"]);
  Assert.Equal(@"Z:\External\other.mp4",catalog.GetMedia(external)!.Path);
  Assert.Equal(@"F:\Media",catalog.GetLibraryFolders()[0].Path);
  Assert.Equal(@"F:\Media\ignored.mp4",catalog.GetLibraryFolders()[0].IgnoredPaths[0]);
  catalog.PreparePortableLocation(@"F:\App",true);
  Assert.Equal(@"F:\Media\film.mp4",catalog.GetMedia(id)!.Path);
 }

 [Theory]
 [InlineData(false)]
 [InlineData(true)]
 public void CopyWithReachableSourceOnlyRelocatesLibraryPaths(bool encrypted)
 {
  var oldApplication=Path.Combine(root,"old");
  var oldLibrary=Path.Combine(oldApplication,"Data","catalog");
  var newApplication=Path.Combine(root,"new");
  var newLibrary=Path.Combine(newApplication,"Data","catalog");
  Directory.CreateDirectory(newLibrary);
  var source=Path.Combine(oldLibrary,"catalog.db");
  var external=Path.Combine(oldApplication,"media","movie.mp4");
  var originalThumbnail=Path.Combine(oldLibrary,"thumbnails","movie.jpg");
  var id=Guid.NewGuid();
  using(var original=new CatalogRepository(source))
  {
   original.Upsert(new MediaItem { Id=id, Path=external, ThumbnailPath=originalThumbnail });
   original.PreparePortableLocation(oldApplication,true);
  }
  const string password="synthetic-storage-test";
  if(encrypted) CatalogEncryption.EnableEncryption(source,password);
  using var key=encrypted?CatalogEncryption.Unlock(source,password):null;
  var destination=Path.Combine(newLibrary,"catalog.db");
  string snapshot;
  using(var original=new CatalogRepository(source,key)) snapshot=original.CreateSafetyCopy(newLibrary,"test");
  File.Move(snapshot,destination);
  if(encrypted) File.Move(CatalogEncryption.KeyFilePath(snapshot),CatalogEncryption.KeyFilePath(destination));
  using var copy=new CatalogRepository(destination,key);
  copy.PreparePortableLocation(newApplication,true);
  Assert.Equal(external,copy.GetMedia(id)!.Path);
  Assert.Equal(Path.Combine(newLibrary,"thumbnails","movie.jpg"),copy.GetMedia(id)!.ThumbnailPath);
  var backups=Directory.GetFiles(Path.Combine(newLibrary,"backups"),"*.db").Length;
  copy.PreparePortableLocation(newApplication,true);
  Assert.Equal(backups,Directory.GetFiles(Path.Combine(newLibrary,"backups"),"*.db").Length);
 }

 [Fact] public void MoveKeepsAStoredEmptyValue()
 {
  using var catalog = new CatalogRepository(Path.Combine(root,"catalog.db"));
  var moved=catalog.Upsert(new MediaItem {Path=@"E:\Media\moved.mp4"});
  // Going back to the quick collection stores the document "null".
  catalog.SetTargetCollection(null);
  catalog.PreparePortableLocation(@"E:\App",true);
  catalog.PreparePortableLocation(@"F:\App",true);
  Assert.Equal(@"F:\Media\moved.mp4",catalog.GetMedia(moved.Id)!.Path);
  Assert.Equal(catalog.GetQuickCollection().Id,catalog.GetTargetCollection().Id);
 }

 [Fact] public void MoveWritesOnlyMediaWhosePathsChange()
 {
  var database=Path.Combine(root,"catalog.db");
  using var catalog=new CatalogRepository(database);
  var kept=catalog.Upsert(new MediaItem {Path=@"Z:\External\kept.mp4",ThumbnailPath=@"Z:\External\kept.jpg"});
  var moved=catalog.Upsert(new MediaItem {Path=@"E:\Media\moved.mp4"});
  catalog.PreparePortableLocation(@"E:\App",true);
  using var audit=new Microsoft.Data.Sqlite.SqliteConnection("Data Source="+database+";Pooling=False");
  audit.Open(); audit.CreateCollation("EFP_ORDINAL",string.CompareOrdinal);
  using (var setup=audit.CreateCommand()) { setup.CommandText="CREATE TABLE test_writes(id TEXT); CREATE TRIGGER test_writes_media AFTER UPDATE ON media BEGIN INSERT INTO test_writes VALUES(NEW.id); END;"; setup.ExecuteNonQuery(); }
  catalog.PreparePortableLocation(@"F:\App",true);
  Assert.Equal(@"F:\Media\moved.mp4",catalog.GetMedia(moved.Id)!.Path);
  long Writes(Guid id) { using var count=audit.CreateCommand(); count.CommandText="SELECT count(*) FROM test_writes WHERE id=$id"; count.Parameters.AddWithValue("$id",id.ToString()); return (long)count.ExecuteScalar()!; }
  Assert.Equal(0,Writes(kept.Id));
  Assert.True(Writes(moved.Id)>0);
 }
 [Fact] public void MoveKeepsTheSpellingOfPathsUnderAnUnchangedLibrary()
 {
  using var catalog=new CatalogRepository(Path.Combine(root,"catalog.db"));
  var spelled=root.ToUpperInvariant()+@"\thumbnails\a.jpg";
  var item=catalog.Upsert(new MediaItem {Path=@"Z:\External\a.mp4",ThumbnailPath=spelled});
  catalog.PreparePortableLocation(@"E:\App",true);
  catalog.PreparePortableLocation(@"F:\App",true);
  Assert.Equal(spelled,catalog.GetMedia(item.Id)!.ThumbnailPath);
 }

 [Fact] public void ThumbnailsOfAFolderNoRecordNamesFollowTheLibraryOnce()
 {
  // A takeover in the profile, copied into a portable folder before FlixyPix recorded where a library lies.
  var library=Path.Combine(root,"portable","Data","Takeover"); Directory.CreateDirectory(Path.Combine(library,"thumbnails"));
  File.WriteAllText(Path.Combine(library,"thumbnails","a.jpg"),"x");
  var gone=Path.Combine(root,"profile","Takeover");
  using var catalog=new CatalogRepository(Path.Combine(library,"catalog.db"));
  var moved=catalog.Upsert(new MediaItem {Path=@"Z:\Media\a.mp4",Kind=MediaKind.Video,ThumbnailPath=Path.Combine(gone,"thumbnails","a.jpg")});
  var foreign=catalog.Upsert(new MediaItem {Path=@"Z:\Media\b.mp4",Kind=MediaKind.Video,ThumbnailPath=@"Z:\Elsewhere\b.jpg"});
  catalog.PreparePortableLocation(Path.Combine(root,"portable"),true);
  Assert.Equal(Path.Combine(library,"thumbnails","a.jpg"),catalog.GetMedia(moved.Id)!.ThumbnailPath);
  Assert.Equal(@"Z:\Elsewhere\b.jpg",catalog.GetMedia(foreign.Id)!.ThumbnailPath);
  Assert.Equal(@"Z:\Media\a.mp4",catalog.GetMedia(moved.Id)!.Path);
  // Checked once: a path into another existing library stays as it is later on.
  catalog.Upsert(catalog.GetMedia(foreign.Id)! with {ThumbnailPath=Path.Combine(gone,"thumbnails","a.jpg")});
  catalog.PreparePortableLocation(Path.Combine(root,"portable"),true);
  Assert.Equal(Path.Combine(gone,"thumbnails","a.jpg"),catalog.GetMedia(foreign.Id)!.ThumbnailPath);
 }

 [Fact] public void LargeJsonFilesBesideTheCatalogDoNotStopTheRelocation()
 {
  // A takeover keeps its migration report (often far above 16 MB) beside the catalog.
  var library=Path.Combine(root,"portable","Data","Takeover"); Directory.CreateDirectory(library);
  var report=Path.Combine(library,"migration-report.json");
  File.WriteAllText(report,"{\"format\":\"flixypix-migration-report\",\"version\":1,\"rows\":[\""+new string('x',17*1024*1024)+"\"]}");
  using var catalog=new CatalogRepository(Path.Combine(library,"catalog.db"));
  var item=catalog.Upsert(new MediaItem {Path=@"E:\Media\a.mp4",Kind=MediaKind.Video});
  catalog.PreparePortableLocation(@"E:\App",true);
  catalog.PreparePortableLocation(@"F:\App",true);
  Assert.Equal(@"F:\Media\a.mp4",catalog.GetMedia(item.Id)!.Path);
  Assert.Equal("flixypix-migration-report",CatalogRepository.LeadingFormat(report));
  // A manifest of that size still stops it: its paths could not be rewritten.
  File.WriteAllText(Path.Combine(library,"queue.json"),"{\"version\":1,\"format\":\"flixypix-media-queue\",\"jobs\":[\""+new string('x',17*1024*1024)+"\"]}");
  Assert.Throws<InvalidDataException>(()=>catalog.PreparePortableLocation(@"G:\App",true));
 }
 [Fact] public void ThumbnailsStayWhileTheirFolderStillExists()
 {
  var library=Path.Combine(root,"second"); Directory.CreateDirectory(Path.Combine(library,"thumbnails"));
  File.WriteAllText(Path.Combine(library,"thumbnails","a.jpg"),"x");
  var other=Path.Combine(root,"first"); Directory.CreateDirectory(Path.Combine(other,"thumbnails"));
  using var catalog=new CatalogRepository(Path.Combine(library,"catalog.db"));
  var item=catalog.Upsert(new MediaItem {Path=@"Z:\a.mp4",Kind=MediaKind.Video,ThumbnailPath=Path.Combine(other,"thumbnails","a.jpg")});
  catalog.PreparePortableLocation(root,false);
  Assert.Equal(Path.Combine(other,"thumbnails","a.jpg"),catalog.GetMedia(item.Id)!.ThumbnailPath);
 }
}

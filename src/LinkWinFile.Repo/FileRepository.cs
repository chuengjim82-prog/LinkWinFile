using FreeSql;
using LinkWinFile.Ent;

namespace LinkWinFile.Repo;

public class FileRepository
{
    private readonly IFreeSql _db;

    public FileRepository(IFreeSql db) => _db = db;

    public ISelect<T> Select<T>() where T : class => _db.Select<T>();

    public ISelect<T1, T2> Select<T1, T2>() where T1 : class where T2 : class => _db.Select<T1, T2>();

    public async Task<T?> GetAsync<T>(object id) where T : class
    {
        var entity = await _db.Select<T>(id).FirstAsync();
        return entity;
    }

    public Task<long> InsertAsync<T>(T entity) where T : class => _db.Insert(entity).ExecuteIdentityAsync();

    public Task<int> UpdateAsync<T>(T entity) where T : class => _db.Update<T>().SetSource(entity).ExecuteAffrowsAsync();

    public Task<int> DeleteAsync<T>(object id) where T : class => _db.Delete<T>(id).ExecuteAffrowsAsync();

    public Task<int> DeleteChunksAsync(long sessionId) =>
        _db.Delete<FileUploadChunk>().Where(x => x.SessionId == sessionId).ExecuteAffrowsAsync();
}

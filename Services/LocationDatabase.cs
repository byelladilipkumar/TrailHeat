using SQLite;
using TrailHeat.Models;

namespace TrailHeat.Services;

public class LocationDatabase
{
    private SQLiteAsyncConnection database;

    public async Task CreateDatabase()
    {
        if (database != null)
            return;

        string databasePath = Path.Combine(FileSystem.AppDataDirectory, "trailheat.db3");

        database = new SQLiteAsyncConnection(databasePath);

        await database.CreateTableAsync<LocationPoint>();
    }

    public async Task SaveLocation(LocationPoint locationPoint)
    {
        await CreateDatabase();

        await database.InsertAsync(locationPoint);
    }

    public async Task<List<LocationPoint>> GetAllLocations()
    {
        await CreateDatabase();

        return await database.Table<LocationPoint>()
            .OrderBy(x => x.SavedTime)
            .ToListAsync();
    }

    public async Task ClearLocations()
    {
        await CreateDatabase();

        await database.DeleteAllAsync<LocationPoint>();
    }
}
using System.Text.Json;
using SpaceShooterGame.Models;

namespace SpaceShooterGame.Services
{
    public class SaveGameService
    {
        private readonly string _saveFilePath;

        public SaveGameService()
        {
            var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _saveFilePath = Path.Combine(appData, "SpaceShooterGame", "savegame.json");
        }

        public void SaveGame(GameState gameState)
        {
            try
            {
                var directory = Path.GetDirectoryName(_saveFilePath);
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory!);

                var json = JsonSerializer.Serialize(gameState, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_saveFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to save game: {ex.Message}");
            }
        }

        public GameState LoadGame()
        {
            try
            {
                if (!File.Exists(_saveFilePath))
                    return new GameState();

                var json = File.ReadAllText(_saveFilePath);
                return JsonSerializer.Deserialize<GameState>(json) ?? new GameState();
            }
            catch
            {
                return new GameState();
            }
        }
    }
}
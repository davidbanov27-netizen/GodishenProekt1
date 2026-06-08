using FootballLeague.Models;
using FootballLeague.Repositories;
using FootballLeague.Services.Interfaces;

namespace FootballLeague.Services
{
    /// <summary>
    /// Бизнес логика за играчи.
    /// Съдържа всички правила: валидна позиция, възраст, номер на фланелка и т.н.
    /// </summary>
    public class PlayerService : IPlayerService
    {
        private readonly PlayersRepository _repo;
        private static readonly string[] ValidPositions = { "GK", "DF", "MF", "FW" };

        public PlayerService(PlayersRepository repo) { _repo = repo; }
        public PlayerService() : this(new PlayersRepository()) { }

        public List<Player> GetPlayers(int? clubId = null, string? position = null, string? search = null)
            => _repo.GetPlayers(clubId, position, search);

        public Player? GetById(int playerId)
            => _repo.GetPlayers(0, "", "").FirstOrDefault(p => p.PlayerId == playerId);

        public ServiceResult Add(Player player)
        {
            var errors = Validate(player);
            if (errors.Count > 0) return ServiceResult.Fail(errors);

            try
            {
                _repo.Add(player);
                return ServiceResult.Ok($"Играчът '{player.FullName}' е добавен успешно.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail(
                    ex.Message.Contains("uq_player_shirt", StringComparison.OrdinalIgnoreCase)
                        ? $"Номер {player.ShirtNumber} вече е зает в този клуб."
                        : ex.Message);
            }
        }

        public ServiceResult Update(Player player)
        {
            var errors = Validate(player);
            if (errors.Count > 0) return ServiceResult.Fail(errors);

            try
            {
                _repo.Update(player);
                return ServiceResult.Ok($"Играчът '{player.FullName}' е обновен.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail(
                    ex.Message.Contains("uq_player_shirt", StringComparison.OrdinalIgnoreCase)
                        ? $"Номер {player.ShirtNumber} вече е зает в този клуб."
                        : ex.Message);
            }
        }

        public ServiceResult Delete(int playerId)
        {
            try
            {
                _repo.Delete(playerId);
                return ServiceResult.Ok("Играчът е изтрит.");
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail(
                    ex.Message.Contains("foreign key", StringComparison.OrdinalIgnoreCase)
                        ? "Не може да изтриете играч с записани голове или картони."
                        : ex.Message);
            }
        }

        // ── Валидация ────────────────────────────────────────────────────────
        private static List<string> Validate(Player p)
        {
            var errors = new List<string>();

            // Пълно име
            if (string.IsNullOrWhiteSpace(p.FullName))
                errors.Add("Пълното име не може да е празно.");
            else if (p.FullName.Trim().Length < 3)
                errors.Add("Пълното име трябва да е поне 3 символа.");
            else if (p.FullName.Trim().Length > 120)
                errors.Add("Пълното име не може да надвишава 120 символа.");

            // Клуб
            if (p.ClubId <= 0)
                errors.Add("Моля, изберете клуб.");

            // Позиция
            if (!ValidPositions.Contains(p.Position))
                errors.Add($"Невалидна позиция. Трябва да е: {string.Join(", ", ValidPositions)}.");

            // Дата на раждане
            if (p.BirthDate == default)
                errors.Add("Датата на раждане е задължителна.");
            else
            {
                int age = DateTime.Today.Year - p.BirthDate.Year
                    - (DateTime.Today.DayOfYear < p.BirthDate.DayOfYear ? 1 : 0);
                if (age < 14)
                    errors.Add($"Играчът е твърде млад ({age} г.). Минимална възраст: 14 год.");
                if (age > 55)
                    errors.Add($"Невалидна дата на раждане (изчислена възраст: {age} г.).");
            }

            // Номер фланелка
            if (p.ShirtNumber.HasValue && (p.ShirtNumber < 1 || p.ShirtNumber > 99))
                errors.Add("Номерът на фланелката трябва да е между 1 и 99.");

            return errors;
        }
    }
}

using FootballLeague.Models;
using FootballLeague.Repositories;
using FootballLeague.Services.Interfaces;

namespace FootballLeague.Services
{
    /// <summary>
    /// Бизнес логика за клубове.
    /// Формите работят само с този клас — не знаят за Repository.
    /// </summary>
    public class ClubService : IClubService
    {
        private readonly ClubsRepository _repo = new();
        public ClubService() { }

        public List<Club> GetAll() => _repo.GetAll();

        public Club? GetById(int id) => _repo.GetAll().FirstOrDefault(c => c.ClubId == id);

        public ServiceResult Add(Club club)
        {
            var errors = Validate(club);
            if (errors.Count > 0) return ServiceResult.Fail(errors);

            // Проверка за дублиране
            if (_repo.GetAll().Any(c => c.Name.Equals(club.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
                return ServiceResult.Fail($"Клуб с име '{club.Name}' вече съществува.");

            try
            {
                _repo.Add(club);
                return ServiceResult.Ok($"Клубът '{club.Name}' е добавен успешно.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Update(Club club)
        {
            var errors = Validate(club);
            if (errors.Count > 0) return ServiceResult.Fail(errors);

            // Дублиране при различен ID
            if (_repo.GetAll().Any(c => c.ClubId != club.ClubId &&
                c.Name.Equals(club.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
                return ServiceResult.Fail($"Клуб с име '{club.Name}' вече съществува.");

            try
            {
                _repo.Update(club);
                return ServiceResult.Ok($"Клубът '{club.Name}' е обновен успешно.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Delete(int clubId)
        {
            try
            {
                _repo.Delete(clubId);
                return ServiceResult.Ok("Клубът е изтрит.");
            }
            catch (Exception ex)
            {
                // MySQL FK constraint → разбираемо съобщение
                return ServiceResult.Fail(
                    ex.Message.Contains("foreign key", StringComparison.OrdinalIgnoreCase)
                        ? "Не може да изтриете клуб с играчи или мачове. Изтрийте ги първо."
                        : ex.Message);
            }
        }

        // ── Валидация ────────────────────────────────────────────────────────
        private static List<string> Validate(Club c)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(c.Name))
                errors.Add("Името на клуба не може да е празно.");
            else if (c.Name.Trim().Length < 2)
                errors.Add("Името трябва да е поне 2 символа.");
            else if (c.Name.Trim().Length > 100)
                errors.Add("Името не може да надвишава 100 символа.");
            return errors;
        }
    }
}

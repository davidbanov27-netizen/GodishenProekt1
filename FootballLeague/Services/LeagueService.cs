using FootballLeague.Models;
using FootballLeague.Repositories;
using FootballLeague.Services.Interfaces;
using System.Text.RegularExpressions;

namespace FootballLeague.Services
{
    /// <summary>
    /// Бизнес логика за лиги: CRUD, участници, генериране на програма.
    /// Съдържа всички правила — Forms само извикват и проверяват ServiceResult.
    /// </summary>
    public class LeagueService : ILeagueService
    {
        private readonly LeaguesRepository     _leaguesRepo = new();
        private readonly LeagueTeamsRepository _teamsRepo   = new();
        private readonly MatchesRepository     _matchesRepo = new();

        public LeagueService() { }

        public List<League> GetAll()  => _leaguesRepo.GetAll();
        public League? GetById(int id) => _leaguesRepo.GetAll().FirstOrDefault(l => l.LeagueId == id);

        // ── CRUD Лига ────────────────────────────────────────────────────────
        public ServiceResult Add(League league)
        {
            var errors = ValidateLeague(league);
            if (errors.Count > 0) return ServiceResult.Fail(errors);

            // Уникална комбинация Лига + Сезон
            if (_leaguesRepo.GetAll().Any(l =>
                l.Name.Equals(league.Name.Trim(), StringComparison.OrdinalIgnoreCase) &&
                l.Season.Equals(league.Season.Trim())))
                return ServiceResult.Fail($"Лига '{league.Name}' за сезон '{league.Season}' вече съществува.");

            try
            {
                _leaguesRepo.Create(league);
                return ServiceResult.Ok($"Лигата '{league.Name} ({league.Season})' е създадена.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Update(League league)
        {
            var errors = ValidateLeague(league);
            if (errors.Count > 0) return ServiceResult.Fail(errors);

            try { _leaguesRepo.Update(league); return ServiceResult.Ok("Лигата е обновена."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Delete(int leagueId)
        {
            try { _leaguesRepo.Delete(leagueId); return ServiceResult.Ok("Лигата е изтрита."); }
            catch (Exception ex)
            {
                return ServiceResult.Fail(
                    ex.Message.Contains("foreign key", StringComparison.OrdinalIgnoreCase)
                        ? "Не може да изтриете лига с генерирана програма. Изтрийте програмата първо."
                        : ex.Message);
            }
        }

        // ── Участници ────────────────────────────────────────────────────────
        public List<Club> GetTeams(int leagueId)
            => _teamsRepo.GetParticipants(leagueId);

        public List<Club> GetAvailableTeams(int leagueId)
            => _teamsRepo.GetAvailableClubs(leagueId);

        public ServiceResult AddTeam(int leagueId, int clubId)
        {
            if (leagueId <= 0) return ServiceResult.Fail("Невалидна лига.");
            if (clubId   <= 0) return ServiceResult.Fail("Невалиден клуб.");

            var existing = _teamsRepo.GetParticipants(leagueId);
            if (existing.Any(c => c.ClubId == clubId))
                return ServiceResult.Fail("Отборът вече участва в тази лига.");

            var league = GetById(leagueId);
            if (league != null && existing.Count >= league.TeamCount)
                return ServiceResult.Fail(
                    $"Лигата е пълна ({existing.Count}/{league.TeamCount} отбора). " +
                    "Увеличете броя отбори или премахнете друг.");

            // Не може в програмата ако вече има генерирани мачове
            if (HasSchedule(leagueId))
                return ServiceResult.Fail("Има генерирана програма. Изтрийте я преди да добавяте отбори.");

            try
            {
                _teamsRepo.AddClub(leagueId, clubId);
                return ServiceResult.Ok("Отборът е добавен към лигата.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult RemoveTeam(int leagueId, int clubId)
        {
            if (HasSchedule(leagueId))
                return ServiceResult.Fail("Има генерирана програма. Изтрийте я преди да премахвате отбори.");

            try
            {
                _teamsRepo.RemoveClub(leagueId, clubId);
                return ServiceResult.Ok("Отборът е премахнат от лигата.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        // ── Програма ─────────────────────────────────────────────────────────
        public ServiceResult GenerateSchedule(int leagueId, bool doubleRound)
        {
            var teams = _teamsRepo.GetParticipants(leagueId);

            // Бизнес правила
            if (teams.Count < 2)
                return ServiceResult.Fail("Нужни са поне 2 отбора за генериране на програма.");
            if (teams.Count % 2 != 0)
                return ServiceResult.Fail(
                    $"Броят отбори ({teams.Count}) трябва да е четен за правилна програма.");
            if (HasSchedule(leagueId))
                return ServiceResult.Fail("Програмата вече е генерирана. Изтрийте я първо.");

            try
            {
                _matchesRepo.GenerateSchedule(leagueId, teams.Select(t => t.ClubId).ToList(), doubleRound);
                int rounds = (teams.Count - 1) * (doubleRound ? 2 : 1);
                int total  = teams.Count / 2 * rounds;
                return ServiceResult.Ok(
                    $"Програмата е генерирана: {rounds} кръга, {total} мача.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult DeleteSchedule(int leagueId)
        {
            try
            {
                _matchesRepo.DeleteSchedule(leagueId);
                return ServiceResult.Ok("Програмата е изтрита.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private bool HasSchedule(int leagueId)
            => _matchesRepo.HasMatches(leagueId);

        private static List<string> ValidateLeague(League l)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(l.Name))
                errors.Add("Името на лигата не може да е празно.");
            else if (l.Name.Trim().Length < 2)
                errors.Add("Името трябва да е поне 2 символа.");

            if (string.IsNullOrWhiteSpace(l.Season))
                errors.Add("Сезонът е задължителен.");
            else if (!Regex.IsMatch(l.Season.Trim(), @"^\d{4}/\d{4}$"))
                errors.Add("Сезонът трябва да е формат ГГГГ/ГГГГ (пример: 2025/2026).");
            else
            {
                var parts = l.Season.Trim().Split('/');
                if (int.Parse(parts[1]) != int.Parse(parts[0]) + 1)
                    errors.Add("Втората година трябва да е с 1 повече от първата.");
            }

            if (l.TeamCount < 2)
                errors.Add("Брят отбори трябва да е поне 2.");
            if (l.TeamCount > 32)
                errors.Add("Броят отбори не може да надвишава 32.");

            return errors;
        }
    }
}

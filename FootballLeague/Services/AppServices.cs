using FootballLeague.Models;
using FootballLeague.Repositories;
using FootballLeague.Services.Interfaces;

namespace FootballLeague.Services
{
    // ════════════════════════════════════════════════════════════════════════
    //  MATCH SERVICE
    // ════════════════════════════════════════════════════════════════════════
    /// <summary>
    /// Бизнес логика за мачове и резултати.
    /// </summary>
    public class MatchService : IMatchService
    {
        private readonly MatchesRepository _repo = new();

        public List<Match> GetMatches(int? leagueId = null, int? round = null, int? clubId = null)
            => _repo.GetMatches(leagueId, round, clubId);

        public Match? GetById(int matchId) => _repo.GetById(matchId);

        public ServiceResult Add(Match match)
        {
            var errors = Validate(match);
            if (errors.Count > 0) return ServiceResult.Fail(errors);
            try
            {
                _repo.Add(match);
                return ServiceResult.Ok("Мачът е добавен успешно.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Update(Match match)
        {
            var errors = Validate(match);
            if (errors.Count > 0) return ServiceResult.Fail(errors);
            try
            {
                _repo.Update(match);
                return ServiceResult.Ok("Мачът е обновен.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Delete(int matchId)
        {
            try { _repo.Delete(matchId); return ServiceResult.Ok("Мачът е изтрит."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult SaveResult(int matchId, int homeGoals, int awayGoals)
        {
            if (homeGoals < 0) return ServiceResult.Fail("Головете на домакина не могат да са отрицателни.");
            if (awayGoals < 0) return ServiceResult.Fail("Головете на госта не могат да са отрицателни.");
            if (homeGoals > 30 || awayGoals > 30)
                return ServiceResult.Fail("Невалиден резултат (максимум 30 гола).");
            try
            {
                _repo.SaveResult(matchId, homeGoals, awayGoals);
                return ServiceResult.Ok($"Резултатът е записан: {homeGoals}:{awayGoals}.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        private static List<string> Validate(Match m)
        {
            var e = new List<string>();
            if (m.LeagueId   <= 0) e.Add("Изберете лига.");
            if (m.HomeClubId <= 0) e.Add("Изберете домакин.");
            if (m.AwayClubId <= 0) e.Add("Изберете гост.");
            if (m.HomeClubId == m.AwayClubId && m.HomeClubId > 0)
                e.Add("Домакинът и гостът не могат да са един и същ отбор.");
            if (m.RoundNo < 1)  e.Add("Кръгът трябва да е поне 1.");
            if (m.RoundNo > 99) e.Add("Кръгът не може да надвишава 99.");
            return e;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    //  TRANSFER SERVICE
    // ════════════════════════════════════════════════════════════════════════
    public class TransferService : ITransferService
    {
        private readonly TransfersRepository _repo = new();

        public TransferService() { }

        public List<Transfer> GetTransfers(int? playerId = null, int? clubId = null,
                                           DateTime? from = null, DateTime? to = null)
            => _repo.GetTransfers(playerId, clubId, from, to);

        public ServiceResult Add(Transfer transfer)
        {
            // Бизнес правила
            if (transfer.PlayerId <= 0)  return ServiceResult.Fail("Изберете играч.");
            if (transfer.ToClubId <= 0)  return ServiceResult.Fail("Изберете клуб дестинация.");
            if (transfer.FromClubId == transfer.ToClubId && transfer.FromClubId > 0)
                return ServiceResult.Fail("Изходящият и входящият клуб не могат да са едни и същи.");
            if (transfer.TransferDate > DateTime.Today)
                return ServiceResult.Fail("Датата на трансфера не може да е в бъдещето.");
            if (transfer.Fee.HasValue && transfer.Fee < 0)
                return ServiceResult.Fail("Сумата не може да е отрицателна.");

            try
            {
                // AddTransfer вътрешно обновява и клуба на играча (транзакция в репото)
                _repo.Add(transfer);
                return ServiceResult.Ok("Трансферът е записан и клубът на играча е обновен.");
            }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult Delete(int transferId)
        {
            try { _repo.Delete(transferId); return ServiceResult.Ok("Трансферът е изтрит."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    //  EVENT SERVICE  (Голове, Картони, Фалове)
    // ════════════════════════════════════════════════════════════════════════
    public class EventService : IEventService
    {
        private readonly EventsRepository  _repo      = new();
        private readonly MatchesRepository _matchRepo = new();

        public EventService() { }

        public List<Goal>   GetGoals(int matchId) => _repo.GetGoals(matchId);
        public List<Card>   GetCards(int matchId) => _repo.GetCards(matchId);
        public List<Foul>   GetFouls(int matchId) => _repo.GetFouls(matchId);

        public ServiceResult AddGoal(Goal goal)
        {
            var e = ValidateEvent(goal.MatchId, goal.PlayerId, goal.Minute);
            if (e != null) return ServiceResult.Fail(e);

            // Играчът трябва да е от един от двата отбора
            var match = _matchRepo.GetById(goal.MatchId);
            if (match != null &&
                goal.ClubId != match.HomeClubId &&
                goal.ClubId != match.AwayClubId)
                return ServiceResult.Fail("Играчът не принадлежи на нито един от двата отбора.");

            try { _repo.AddGoal(goal); return ServiceResult.Ok("Голът е добавен."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult AddCard(Card card)
        {
            var e = ValidateEvent(card.MatchId, card.PlayerId, card.Minute);
            if (e != null) return ServiceResult.Fail(e);

            // Проверка за вторичен жълт → автоматично червен
            var existing = _repo.GetCards(card.MatchId)
                .Where(c => c.PlayerId == card.PlayerId && c.CardType == "Yellow")
                .ToList();

            if (existing.Count >= 1 && card.CardType == "Yellow")
                return ServiceResult.Fail(
                    $"Играчът вече има жълт картон в този мач. " +
                    "При втори жълт добавете директно Червен картон.");

            var match = _matchRepo.GetById(card.MatchId);
            if (match != null &&
                card.PlayerId > 0 &&
                card.Minute > 0)
            { /* valid */ }

            try { _repo.AddCard(card); return ServiceResult.Ok("Картонът е добавен."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult AddFoul(Foul foul)
        {
            var e = ValidateEvent(foul.MatchId, foul.PlayerId, foul.Minute);
            if (e != null) return ServiceResult.Fail(e);
            try { _repo.AddFoul(foul); return ServiceResult.Ok("Нарушението е добавено."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult DeleteGoal(int goalId)
        {
            try { _repo.DeleteGoal(goalId); return ServiceResult.Ok("Голът е изтрит."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult DeleteCard(int cardId)
        {
            try { _repo.DeleteCard(cardId); return ServiceResult.Ok("Картонът е изтрит."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public ServiceResult DeleteFoul(int foulId)
        {
            try { _repo.DeleteFoul(foulId); return ServiceResult.Ok("Нарушението е изтрито."); }
            catch (Exception ex) { return ServiceResult.Fail(ex); }
        }

        public (int homeGoals, int awayGoals) CountGoals(int matchId, int homeClubId)
            => _repo.CountGoals(matchId, homeClubId);

        private static string? ValidateEvent(int matchId, int playerId, int minute)
        {
            if (matchId  <= 0) return "Невалиден мач.";
            if (playerId <= 0) return "Изберете играч.";
            if (minute    < 1) return "Минутата трябва да е поне 1.";
            if (minute   > 120) return "Минутата не може да надвишава 120.";
            return null;
        }
    }

    // ════════════════════════════════════════════════════════════════════════
    //  STANDINGS SERVICE
    // ════════════════════════════════════════════════════════════════════════
    public class StandingsService : IStandingsService
    {
        private readonly StandingsRepository _repo = new();

        public StandingsService() { }

        public List<Standing> GetStandings(int leagueId)
        {
            if (leagueId <= 0) return new List<Standing>();
            return _repo.GetStandings(leagueId);
        }

        public (int pts1, int pts2) GetHeadToHead(int leagueId, int clubId1, int clubId2)
            => _repo.GetHeadToHead(leagueId, clubId1, clubId2);
    }
}

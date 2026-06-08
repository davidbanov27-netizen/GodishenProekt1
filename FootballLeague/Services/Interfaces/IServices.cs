using FootballLeague.Models;

namespace FootballLeague.Services.Interfaces
{
    public interface IClubService
    {
        List<Club>    GetAll();
        Club?         GetById(int id);
        ServiceResult Add(Club club);
        ServiceResult Update(Club club);
        ServiceResult Delete(int clubId);
    }

    public interface ILeagueService
    {
        List<League>  GetAll();
        League?       GetById(int id);
        ServiceResult Add(League league);
        ServiceResult Update(League league);
        ServiceResult Delete(int leagueId);
        ServiceResult AddTeam(int leagueId, int clubId);
        ServiceResult RemoveTeam(int leagueId, int clubId);
        List<Club>    GetTeams(int leagueId);
        List<Club>    GetAvailableTeams(int leagueId);
        ServiceResult GenerateSchedule(int leagueId, bool doubleRound);
        ServiceResult DeleteSchedule(int leagueId);
    }

    public interface IMatchService
    {
        List<Match>   GetMatches(int? leagueId = null, int? round = null, int? clubId = null);
        Match?        GetById(int matchId);
        ServiceResult Add(Match match);
        ServiceResult Update(Match match);
        ServiceResult Delete(int matchId);
        ServiceResult SaveResult(int matchId, int homeGoals, int awayGoals);
    }

    public interface IPlayerService
    {
        List<Player>  GetPlayers(int? clubId = null, string? position = null, string? search = null);
        Player?       GetById(int playerId);
        ServiceResult Add(Player player);
        ServiceResult Update(Player player);
        ServiceResult Delete(int playerId);
    }

    public interface ITransferService
    {
        List<Transfer> GetTransfers(int? playerId = null, int? clubId = null, DateTime? from = null, DateTime? to = null);
        ServiceResult  Add(Transfer transfer);
        ServiceResult  Delete(int transferId);
    }

    public interface IStandingsService
    {
        List<Standing> GetStandings(int leagueId);
        (int pts1, int pts2) GetHeadToHead(int leagueId, int clubId1, int clubId2);
    }

    public interface IEventService
    {
        List<Goal>   GetGoals(int matchId);
        List<Card>   GetCards(int matchId);
        List<Foul>   GetFouls(int matchId);
        ServiceResult AddGoal(Goal goal);
        ServiceResult AddCard(Card card);
        ServiceResult AddFoul(Foul foul);
        ServiceResult DeleteGoal(int goalId);
        ServiceResult DeleteCard(int cardId);
        ServiceResult DeleteFoul(int foulId);
        (int homeGoals, int awayGoals) CountGoals(int matchId, int homeClubId);
    }
}

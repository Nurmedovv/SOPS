using System.Collections.Generic;
using System.ServiceModel;
using System.ServiceModel.Web;
using Lab2.Shared;

namespace WcfService;

// Контракт WCF-службы, опубликованный по REST-привязке (webHttpBinding)
[ServiceContract]
public interface IClubService
{
    [OperationContract]
    [WebGet(UriTemplate = "/clubs", ResponseFormat = WebMessageFormat.Json)]
    List<ClubDto> GetClubs();

    [OperationContract]
    [WebGet(UriTemplate = "/clubs/{clubId}/players", ResponseFormat = WebMessageFormat.Json)]
    TableData GetPlayers(string clubId);

    [OperationContract]
    [WebInvoke(UriTemplate = "/players/update", Method = "POST",
        RequestFormat = WebMessageFormat.Json, ResponseFormat = WebMessageFormat.Json)]
    UpdateResult UpdatePlayer(PlayerUpdate update);
}

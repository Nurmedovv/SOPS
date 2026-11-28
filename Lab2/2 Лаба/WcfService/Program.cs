using System;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.ServiceModel.Web;
using Lab2.Shared;

namespace WcfService;

internal static class Program
{
    private const string BaseUrl = "http://localhost:5201/";

    private static void Main()
    {
        var host = new ServiceHost(typeof(ClubService), new Uri(BaseUrl));

        // REST-привязка: JSON поверх обычного HTTP
        var endpoint = host.AddServiceEndpoint(typeof(IClubService), new WebHttpBinding(), "");
        endpoint.Behaviors.Add(new WebHttpBehavior());
        // публикация метаданных, чтобы был доступен WSDL
        host.Description.Behaviors.Add(new ServiceMetadataBehavior { HttpGetEnabled = true });

        host.Open();

        FileLog.Write("wcf-service",
            $"Служба запущена: {BaseUrl} (REST, webHttpBinding), база: {ClubService.FindDatabase()}");

        Console.WriteLine("WCF-служба (REST) запущена:");
        Console.WriteLine("  GET  " + BaseUrl + "clubs");
        Console.WriteLine("  GET  " + BaseUrl + "clubs/{clubId}/players");
        Console.WriteLine("  POST " + BaseUrl + "players/update");
        Console.WriteLine("  WSDL " + BaseUrl + "?wsdl");
        Console.WriteLine();
        Console.WriteLine("Нажмите Enter для остановки...");
        Console.ReadLine();
        host.Close();
    }
}

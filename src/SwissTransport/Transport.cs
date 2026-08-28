using System;
using System.IO;
using System.Net;
using Newtonsoft.Json;

namespace SwissTransport
{
    public class Transport : ITransport
    {
        private const string ApiBaseUrl = "https://transport.opendata.ch/v1/";

        static Transport()
        {
            // transport.opendata.ch erzwingt heute TLS 1.2. Das .NET Framework 4.5.2
            // waehlt standardmaessig noch TLS 1.0/1.1, wodurch jede Anfrage mit einer
            // WebException fehlschlaegt. Deshalb TLS 1.2 explizit aktivieren.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        public Stations GetStations(string query)
        {
            var url = ApiBaseUrl + "locations?query=" + Encode(query);
            return GetResponse<Stations>(url,
                new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }

        public StationBoardRoot GetStationBoard(string station, string id)
        {
            var url = ApiBaseUrl + "stationboard?station=" + Encode(station) + "&id=" + Encode(id);
            return GetResponse<StationBoardRoot>(url);
        }

        public Connections GetConnections(string fromStation, string toStation)
        {
            return GetConnections(fromStation, toStation, null, null);
        }

        public Connections GetConnections(string fromStation, string toStation, string date, string time)
        {
            var url = ApiBaseUrl + "connections?from=" + Encode(fromStation) + "&to=" + Encode(toStation);

            if (!string.IsNullOrEmpty(date))
            {
                url += "&date=" + Encode(date);
            }

            if (!string.IsNullOrEmpty(time))
            {
                url += "&time=" + Encode(time);
            }

            return GetResponse<Connections>(url);
        }

        private static string Encode(string value)
        {
            return Uri.EscapeDataString(value ?? string.Empty);
        }

        private static T GetResponse<T>(string url, JsonSerializerSettings settings = null)
        {
            var request = CreateWebRequest(url);

            using (var response = request.GetResponse())
            using (var responseStream = response.GetResponseStream())
            {
                if (responseStream == null)
                {
                    return default(T);
                }

                using (var reader = new StreamReader(responseStream))
                {
                    var message = reader.ReadToEnd();
                    return JsonConvert.DeserializeObject<T>(message, settings);
                }
            }
        }

        private static WebRequest CreateWebRequest(string url)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.UserAgent = "MyTransportApp";
            request.Timeout = 15000;

            var webProxy = WebRequest.DefaultWebProxy;
            if (webProxy != null)
            {
                webProxy.Credentials = CredentialCache.DefaultNetworkCredentials;
                request.Proxy = webProxy;
            }

            return request;
        }
    }
}

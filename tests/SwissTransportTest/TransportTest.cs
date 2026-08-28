using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace SwissTransport
{
    [TestClass]
    public class TransportTest
    {
        private readonly ITransport testee = new Transport();

        [TestMethod]
        public void Locations()
        {
            var stations = testee.GetStations("Sursee");

            Assert.IsNotNull(stations);
            Assert.IsNotNull(stations.StationList);
            Assert.IsTrue(stations.StationList.Count > 0);
        }

        [TestMethod]
        public void StationBoard()
        {
            var stationBoard = testee.GetStationBoard("Sursee", "8502007");

            Assert.IsNotNull(stationBoard);
        }

        [TestMethod]
        public void Connections()
        {
            var connections = testee.GetConnections("Sursee", "Luzern");

            Assert.IsNotNull(connections);
        }
    }
}

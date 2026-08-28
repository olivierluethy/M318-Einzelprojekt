using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using SwissTransport;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms;
using GMap.NET.WindowsForms.Markers;
using System.Net;
using System.IO;

namespace MyTransportApp
{
  public partial class Karte : Form
  {
    private readonly ITransport _transport = new Transport();

    public Karte()
    {
      InitializeComponent();
    }

    private void MöglicheVerbindungenVonStationen_Click(object sender, EventArgs e)
    {
      this.Hide();
      Alle_Verbindungen_für_Station f1 = new Alle_Verbindungen_für_Station();
      f1.ShowDialog();
      this.Close();
    }

    private void VerbindungenFinden_Click(object sender, EventArgs e)
    {
      this.Hide();
      Form1 f1 = new Form1();
      f1.ShowDialog();
      this.Close();
    }

    private void Station_suchen_Click(object sender, EventArgs e)
    {
      Coordinates.Items.Clear();

      try
      {
        var stationList = _transport.GetStations(Name_von_Station.Text)?.StationList;
        var first = stationList != null && stationList.Count > 0 ? stationList[0] : null;

        if (first?.Coordinate == null)
        {
          MessageBox.Show("Es wurden leider keine Koordinaten zu dieser Station gefunden.");
          return;
        }

        Coordinates.Items.Add("X: " + first.Coordinate.XCoordinate + "    Y: " + first.Coordinate.YCoordinate);

        var stationBoardRoot = _transport.GetStationBoard(Name_von_Station.Text, string.Empty);
        ShowMap(stationBoardRoot);
      }
      catch
      {
        MessageBox.Show("Es wurden leider keine Koordinaten zu dieser Station gefunden.");
      }
    }

    private void gMapControl1_Load(object sender, EventArgs e)
    {
      gMapControl1.DragButton = MouseButtons.Left;
      gMapControl1.CanDragMap = true;
      gMapControl1.MapProvider = GMapProviders.GoogleMap;
      gMapControl1.MinZoom = 0;
      gMapControl1.MaxZoom = 24;
      gMapControl1.Zoom = 9;
      gMapControl1.AutoScroll = true;
    }

    private void ShowMap(StationBoardRoot stationBoardRoot)
    {
      if (stationBoardRoot?.Station?.Coordinate == null)
      {
        return;
      }

      double lat = stationBoardRoot.Station.Coordinate.XCoordinate;
      double lng = stationBoardRoot.Station.Coordinate.YCoordinate;
      gMapControl1.Position = new PointLatLng(lat, lng);
      gMapControl1.Zoom = 18;
      gMapControl1.MarkersEnabled = true;
    }

    private void Karte_Load(object sender, EventArgs e)
    {
      try
      {
        using (var client = new WebClient())
        using (client.OpenRead("http://google.com/generate_204"))
          return;
      }
      catch
      {
        MessageBox.Show("Keine Verbindung zur SBB-API möglich. Bitte Internetverbindung prüfen.");
        this.Close();
      }

      gMapControl1.Overlays.Clear();
    }

    private void Name_von_Station_TextChanged(object sender, EventArgs e)
    {
      var query = Name_von_Station.Text;

      // Erst ab zwei Zeichen suchen (siehe Verbindungssuche).
      if (query.Length < 2)
      {
        return;
      }

      try
      {
        var stations = _transport.GetStations(query);

        Name_von_Station.Items.Clear();
        if (stations?.StationList != null)
        {
          foreach (var station in stations.StationList)
          {
            Name_von_Station.Items.Add(station.Name);
          }
        }
      }
      catch
      {
        // Netzwerk-/Zwischenfehler ignorieren.
      }

      Name_von_Station.SelectionStart = Name_von_Station.Text.Length;
    }
  }
}

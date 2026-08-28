using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using SwissTransport;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using System.IO;

namespace MyTransportApp
{
  public partial class Alle_Verbindungen_für_Station : Form
  {
    
    private readonly ITransport _transport = new Transport();

    public Alle_Verbindungen_für_Station()
    {
      InitializeComponent();
    }

    private void Karte_Click(object sender, EventArgs e)
    {
      this.Hide();
      Karte f1 = new Karte();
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

    private void abfahrtstafel_anzeigen_Click(object sender, EventArgs e)
    {
      abfahrtstafel.Rows.Clear();

      try
      {
        var stationBoard = _transport.GetStationBoard(Station.Text, string.Empty);

        if (stationBoard?.Entries == null || stationBoard.Entries.Count == 0)
        {
          MessageBox.Show("Es wurden leider keine Abfahrten von dieser Station gefunden.");
          return;
        }

        foreach (var entry in stationBoard.Entries)
        {
          var ziel = string.IsNullOrEmpty(entry.To) ? entry.Name : entry.To;
          var abfahrt = entry.Stop != null ? entry.Stop.Departure.ToString("HH:mm") : "";

          abfahrtstafel.Rows.Add(new[] { ziel, abfahrt });
        }
      }
      catch (Exception ex)
      {
        MessageBox.Show("Es wurden leider keine Abfahrten gefunden: " + ex.Message);
      }
    }

    private void Station_TextChanged(object sender, EventArgs e)
    {
      var query = Station.Text;

      // Erst ab zwei Zeichen suchen (siehe Verbindungssuche).
      if (query.Length < 2)
      {
        return;
      }

      try
      {
        var stations = _transport.GetStations(query);

        Station.Items.Clear();
        if (stations?.StationList != null)
        {
          foreach (var station in stations.StationList)
          {
            Station.Items.Add(station.Name);
          }
        }
      }
      catch
      {
        // Netzwerk-/Zwischenfehler ignorieren.
      }

      Station.SelectionStart = Station.Text.Length;
    }

    private void Alle_Verbindungen_für_Station_Load(object sender, EventArgs e)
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
    }
  }
}

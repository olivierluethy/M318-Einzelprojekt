using SwissTransport;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Mail;
using System.Net;
using System.IO;

namespace MyTransportApp
{
  public partial class Form1 : Form
  {
    private readonly ITransport _transport = new Transport();

    public Form1()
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

    private void Abfahrtstafel_Click(object sender, EventArgs e)
    {
      this.Hide();
      Alle_Verbindungen_für_Station f1 = new Alle_Verbindungen_für_Station();
      f1.ShowDialog();
      this.Close();
    }

    private void Nach_Verbindungen_Suchen_Click(object sender, EventArgs e)
    {
      VorschlaegeChangesGrid.Rows.Clear();

      var VonA = (tbx_A.Text);
      var VonB = (tbx_B.Text);
      var date = (DatumBox.Value).ToString("yyyy-MM-dd");
      var time = (ZeitBox.Value).ToString("HH:mm");

      try
      {
        var connections = _transport.GetConnections(VonA, VonB, date, time)?.ConnectionList;

        if (connections == null || connections.Count == 0)
        {
          MessageBox.Show("Es wurden keine Verbindungen gefunden.");
          return;
        }

        foreach (var connection in connections)
        {
          DateTimeOffset departure;
          var abfahrt = DateTimeOffset.TryParse(connection.From?.Departure, out departure)
            ? departure.ToString("HH:mm")
            : "";

          VorschlaegeChangesGrid.Rows.Add(new[] { VonA, VonB, abfahrt, connection.From?.Platform });
        }
      }
      catch (Exception ex)
      {
        MessageBox.Show("Es wurden keine Verbindungen gefunden: " + ex.Message);
      }
    }

    private void tbx_A_TextChanged(object sender, EventArgs e)
    {
      UpdateStationSuggestions(tbx_A);
    }

    private void tbx_B_TextChanged(object sender, EventArgs e)
    {
      UpdateStationSuggestions(tbx_B);
    }

    private void UpdateStationSuggestions(ComboBox box)
    {
      var query = box.Text;

      // Erst ab zwei Zeichen suchen: entlastet die API und vermeidet
      // eine blockierte Oberflaeche bei jedem einzelnen Tastendruck.
      if (query.Length < 2)
      {
        return;
      }

      try
      {
        var stations = _transport.GetStations(query);

        box.Items.Clear();
        if (stations?.StationList != null)
        {
          foreach (var station in stations.StationList)
          {
            box.Items.Add(station.Name);
          }
        }
      }
      catch
      {
        // Netzwerk-/Zwischenfehler ignorieren: bestehende Vorschlaege bleiben erhalten.
      }

      box.SelectionStart = box.Text.Length;
    }

    private void Form1_Load(object sender, EventArgs e)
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
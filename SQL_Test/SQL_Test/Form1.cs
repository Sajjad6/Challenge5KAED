// Decompiled with JetBrains decompiler
// Type: SQL_Test.Form1
// Assembly: SQL_Test, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: C5C37E6A-631B-4EF9-BBFB-B035730EBEA1
// Assembly location: D:\WeTransfer\wetransfer_setting_2025-10-09_1032\setting\Start\SQL_Test.exe

using CustomControl;
using SQL_Test.Properties;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

#nullable disable
namespace SQL_Test;

public class Form1 : Form
{
  private TcpListener server;
  private bool isRunning;
  private SQLiteConnection conn;
  private DataTable allData;
  private int currentGroupStart = 1;
  private int groupsPerPage = 3;
  private PrintDocument printDocument = new PrintDocument();
  private int currentPrintRowIndex = 0;
  private DataTable printData;
  private IContainer components = (IContainer) null;
  private DataGridView dataGridView1;
  private TextBox txtName;
  private TextBox txtID;
  private TextBox txtRank;
  private TextBox txtLog;
  private TextBox txtUnit;
  private TextBox txtNum;
  private TextBox txtDate;
  private PictureBox pictureBox2;
  private ImageButton addButton;
  private Panel panel1;
  private ImageButton imageButton1;
  private ImageButton updateButton0;
  private ImageButton imageButton2;
  private ImageButton imageButton3;
  private ImageButton imageButton4;
  private ImageButton imageButton5;
  private ImageButton printButton;
  private ImageButton imageButton6;
  private ImageButton imageButton7;

  public Form1()
  {
    this.AutoScaleMode = AutoScaleMode.None;
    this.InitializeComponent();
    this.dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    this.InitializeDatabase();
    this.txtDate.Text = DateTime.Now.ToString("dd-MM-yyyy");
    this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
    this.printDocument.PrintPage += new PrintPageEventHandler(this.PrintDocument_PrintPage);
  }

  private void ConfigureDataGridView()
  {
    this.dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor = this.dataGridView1.ColumnHeadersDefaultCellStyle.BackColor;
    this.dataGridView1.AllowUserToResizeRows = false;
    this.dataGridView1.AllowUserToResizeColumns = false;
    this.dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
    this.dataGridView1.RowHeadersVisible = false;
    this.dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    this.dataGridView1.ReadOnly = false;
  }

  private async void ProcessClient(TcpClient client)
  {
    try
    {
      NetworkStream stream = client.GetStream();
      byte[] buffer = new byte[1024 /*0x0400*/];
      StringBuilder dataBuffer = new StringBuilder();
      while (client.Connected)
      {
        try
        {
          int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
          if (bytesRead == 0)
          {
            this.LogMessage("Client disconnected.");
            break;
          }
          string receivedData = Encoding.ASCII.GetString(buffer, 0, bytesRead);
          dataBuffer.Append(receivedData);
          string fullData = dataBuffer.ToString();
          string[] packets = fullData.Split(new string[1]
          {
            "\r\n"
          }, StringSplitOptions.None);
          for (int i = 0; i < packets.Length - 1; ++i)
          {
            string packet = packets[i].Trim();
            if (!string.IsNullOrEmpty(packet))
            {
              string response = this.ProcessRequest(packet);
              this.LogMessage("Received: " + packet);
              this.LogMessage("Response: " + response);
              string normalizedResponse = (response ?? string.Empty).TrimEnd('\r', '\n');
              byte[] responseData = Encoding.ASCII.GetBytes(normalizedResponse + "\r\n");
              await stream.WriteAsync(responseData, 0, responseData.Length);
              response = (string) null;
              normalizedResponse = (string) null;
              responseData = (byte[]) null;
            }
            packet = (string) null;
          }
          if (!fullData.EndsWith("\r\n") && packets.Length != 0)
          {
            dataBuffer.Clear();
            dataBuffer.Append(packets[packets.Length - 1]);
          }
          else
            dataBuffer.Clear();
          receivedData = (string) null;
          fullData = (string) null;
          packets = (string[]) null;
        }
        catch (Exception ex)
        {
          this.LogMessage("Error in communication: " + ex.Message);
          break;
        }
      }
      stream = (NetworkStream) null;
      buffer = (byte[]) null;
      dataBuffer = (StringBuilder) null;
    }
    catch (Exception ex)
    {
      this.LogMessage("Error: " + ex.Message);
    }
    finally
    {
      client.Close();
      this.LogMessage("Connection closed.");
    }
  }

  private string ProcessRequest(string request)
  {
    if (string.IsNullOrWhiteSpace(request) || !request.StartsWith("$") || !request.Contains("*"))
      return "INVALID REQUEST";
    int asteriskIndex = request.IndexOf('*');
    string messageWithoutChecksum = request.Substring(0, asteriskIndex);
    string providedChecksum = request.Substring(asteriskIndex + 1).Trim();
    string computedChecksum = this.CalculateChecksum(messageWithoutChecksum);
    if (!string.Equals(providedChecksum, computedChecksum, StringComparison.OrdinalIgnoreCase))
      return "CHECKSUM MISMATCH";
    string payload = messageWithoutChecksum.Substring(1);
    string[] parts = payload.Split(',');
    switch (parts[0].ToUpperInvariant())
    {
      case "PLAYER":
        return this.HandlePlayerPacket(parts);
      case "SCORE":
        return this.HandleScorePacket(parts);
      default:
        return "UNKNOWN PACKET TYPE";
    }
  }

  private string HandlePlayerPacket(string[] parts)
  {
    if (parts.Length < 2)
      return "Invalid PLAYER packet format.";
    try
    {
      int result;
      if (!int.TryParse(parts[1].TrimEnd('*'), out result))
        return "Invalid PLAYER No.";
      string str = this.txtDate.Text.Trim();
      if (string.IsNullOrEmpty(str))
        return "Date field is empty.";
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand("SELECT No, ID FROM Participants WHERE No = @no AND Date = @date", this.conn))
      {
        sqLiteCommand.Parameters.AddWithValue("@no", (object) result);
        sqLiteCommand.Parameters.AddWithValue("@date", (object) str);
        using (SQLiteDataReader sqLiteDataReader = sqLiteCommand.ExecuteReader())
        {
          if (!sqLiteDataReader.Read())
            return "No data found for the given No and Date.";
          string message = $"$PLAYER,{sqLiteDataReader.GetInt32(0)},{sqLiteDataReader.GetString(1)}";
          string checksum = this.CalculateChecksum(message);
          return $"{message}*{checksum}\r\n";
        }
      }
    }
    catch (Exception ex)
    {
      return "Error processing PLAYER packet: " + ex.Message;
    }
  }

  private string HandleScorePacket(string[] parts)
  {
    if (parts == null || parts.Length < 5)
      return "INVALID SCORE PACKET FORMAT";
    try
    {
      if (!int.TryParse(parts[1], out int targetNo))
        return "INVALID NO IN SCORE PACKET";
      if (!int.TryParse(parts[3], out int scoreIndex) || !int.TryParse(parts[4], out int scoreValue))
        return "INVALID SCORE VALUE";
      if (scoreIndex < 1 || scoreIndex > 20)
        return "INVALID SCORE INDEX";
      string str = this.txtDate.Text.Trim();
      if (string.IsNullOrEmpty(str))
        return "DATE FIELD IS EMPTY";
      using (SQLiteCommand sqLiteCommand1 = new SQLiteCommand("SELECT * FROM Participants WHERE No = @no AND Date = @date", this.conn))
      {
        sqLiteCommand1.Parameters.AddWithValue("@no", (object) targetNo);
        sqLiteCommand1.Parameters.AddWithValue("@date", (object) str);
        using (SQLiteDataReader sqLiteDataReader = sqLiteCommand1.ExecuteReader())
        {
          if (!sqLiteDataReader.Read())
            return $"No {targetNo} not found for the given date.";
          int sumExistingScores = 0;
          int previousValueAtIndex = 0;
          for (int index = 1; index <= 20; ++index)
          {
            string name = $"Score{index}";
            int int32 = sqLiteDataReader.GetInt32(sqLiteDataReader.GetOrdinal(name));
            sumExistingScores += int32;
            if (index == scoreIndex)
              previousValueAtIndex = int32;
          }
          int newTotal = sumExistingScores - previousValueAtIndex + scoreValue;
          using (SQLiteCommand sqLiteCommand2 = new SQLiteCommand($"UPDATE Participants SET Score{scoreIndex} = @score WHERE No = @no AND Date = @date", this.conn))
          {
            sqLiteCommand2.Parameters.AddWithValue("@score", (object) scoreValue);
            sqLiteCommand2.Parameters.AddWithValue("@no", (object) targetNo);
            sqLiteCommand2.Parameters.AddWithValue("@date", (object) str);
            sqLiteCommand2.ExecuteNonQuery();
          }
          using (SQLiteCommand sqLiteCommand3 = new SQLiteCommand("UPDATE Participants SET Total = @total WHERE No = @no AND Date = @date", this.conn))
          {
            sqLiteCommand3.Parameters.AddWithValue("@total", (object) newTotal);
            sqLiteCommand3.Parameters.AddWithValue("@no", (object) targetNo);
            sqLiteCommand3.Parameters.AddWithValue("@date", (object) str);
            sqLiteCommand3.ExecuteNonQuery();
          }
          this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
          return $"Score {scoreValue} saved to No {targetNo}. Total updated to {newTotal}.";
        }
      }
    }
    catch (Exception ex)
    {
      return "ERROR PROCESSING SCORE PACKET: " + ex.Message;
    }
  }

  private void dataGridView1_SelectionChanged(object sender, EventArgs e)
  {
    try
    {
      if (this.dataGridView1.SelectedRows.Count <= 0)
        return;
      DataGridViewRow selectedRow = this.dataGridView1.SelectedRows[0];
      this.txtName.Text = selectedRow.Cells["Name"].Value?.ToString() ?? string.Empty;
      this.txtID.Text = selectedRow.Cells["ID"].Value?.ToString() ?? string.Empty;
      this.txtRank.Text = selectedRow.Cells["Rank"].Value?.ToString() ?? string.Empty;
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error: " + ex.Message);
    }
  }

  private string GetParticipantID(int no)
  {
    try
    {
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand("SELECT ID FROM Participants WHERE No = @no", this.conn))
      {
        sqLiteCommand.Parameters.AddWithValue("@no", (object) no);
        return sqLiteCommand.ExecuteScalar()?.ToString();
      }
    }
    catch (Exception ex)
    {
      this.LogMessage($"Error fetching ID for No {no}: {ex.Message}");
      return (string) null;
    }
  }

  private string CalculateChecksum(string message)
  {
    byte num = 0;
    foreach (char ch in message)
      num ^= (byte) ch;
    return num.ToString("X2");
  }

  private void InitializeDatabase()
  {
    try
    {
      this.conn = new SQLiteConnection($"Data Source=Participants.db;Version=3;");
      this.conn.Open();
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand("\r\n        CREATE TABLE IF NOT EXISTS Participants (\r\n            GroupNo INTEGER NOT NULL,\r\n            No INTEGER NOT NULL,\r\n            Name TEXT NOT NULL,\r\n            ID TEXT NOT NULL,\r\n            Rank TEXT NOT NULL,\r\n            Unit TEXT NOT NULL,\r\n            Date TEXT NOT NULL,\r\n            Score1 INTEGER DEFAULT 0,\r\n            Score2 INTEGER DEFAULT 0,\r\n            Score3 INTEGER DEFAULT 0,\r\n            Score4 INTEGER DEFAULT 0,\r\n            Score5 INTEGER DEFAULT 0,\r\n            Score6 INTEGER DEFAULT 0,\r\n            Score7 INTEGER DEFAULT 0,\r\n            Score8 INTEGER DEFAULT 0,\r\n            Score9 INTEGER DEFAULT 0,\r\n            Score10 INTEGER DEFAULT 0,\r\n            Score11 INTEGER DEFAULT 0,\r\n            Score12 INTEGER DEFAULT 0,\r\n            Score13 INTEGER DEFAULT 0,\r\n            Score14 INTEGER DEFAULT 0,\r\n            Score15 INTEGER DEFAULT 0,\r\n            Score16 INTEGER DEFAULT 0,\r\n            Score17 INTEGER DEFAULT 0,\r\n            Score18 INTEGER DEFAULT 0,\r\n            Score19 INTEGER DEFAULT 0,\r\n            Score20 INTEGER DEFAULT 0,\r\n            Total INTEGER DEFAULT 0\r\n        );", this.conn))
        sqLiteCommand.ExecuteNonQuery();
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Database initialization failed: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void LoadFilteredDataFromDatabase()
  {
    if (this.allData == null)
      this.allData = new DataTable();
    else
      this.allData.Clear();
    string commandText = "SELECT * FROM Participants WHERE Date = @inputDate ORDER BY GroupNo, No";
    try
    {
      string str = this.txtDate.Text.Trim();
      using (SQLiteCommand cmd = new SQLiteCommand(commandText, this.conn))
      {
        cmd.Parameters.AddWithValue("@inputDate", (object) str);
        new SQLiteDataAdapter(cmd).Fill(this.allData);
        if (this.allData.Rows.Count != 0)
          return;
        int num = (int) MessageBox.Show("There is no data for the specified date.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while loading data: " + ex.Message, "Eror", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void LoadFilteredDataFromDatabase(string date)
  {
    try
    {
      using (SQLiteCommand cmd = new SQLiteCommand("SELECT * FROM Participants WHERE Date = @date ORDER BY No", this.conn))
      {
        cmd.Parameters.AddWithValue("@date", (object) date);
        using (SQLiteDataAdapter sqLiteDataAdapter = new SQLiteDataAdapter(cmd))
        {
          this.allData = new DataTable();
          sqLiteDataAdapter.Fill(this.allData);
        }
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while loading data: " + ex.Message, "Eror", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void LoadDataToGrid(int startGroup, int groupCount)
  {
    this.LoadFilteredDataFromDatabase();
    if (this.allData == null || this.allData.Rows.Count == 0)
    {
      this.dataGridView1.DataSource = (object) null;
      this.UpdateTotalCount(this.allData);
    }
    else
    {
      try
      {
        int num = startGroup + groupCount - 1;
        DataRow[] source = this.allData.Select($"GroupNo >= {startGroup} AND GroupNo <= {num}");
        this.dataGridView1.DataSource = source.Length == 0 ? (object) this.allData.Clone() : (object) ((IEnumerable<DataRow>) source).CopyToDataTable<DataRow>();
        this.UpdateTotalCount(this.allData);
        this.AdjustDataGridViewStyle();
      }
      catch (Exception ex)
      {
        int num = (int) MessageBox.Show("Error occurred while loading data: " + ex.Message, "Eror", MessageBoxButtons.OK, MessageBoxIcon.Hand);
      }
    }
  }

  private void AdjustDataGridViewStyle()
  {
    this.dataGridView1.DefaultCellStyle.Font = new Font("Arial", 14f);
    this.dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Arial", 16f, FontStyle.Bold);
    this.dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
    foreach (DataGridViewColumn column in (BaseCollection) this.dataGridView1.Columns)
    {
      column.Width = !(column.Name == "Name") ? 150 : 200;
      column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
      column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
    }
    this.dataGridView1.ScrollBars = ScrollBars.Horizontal;
    if (this.dataGridView1.Rows.Count > 0)
    {
      int num = (this.dataGridView1.Height - this.dataGridView1.ColumnHeadersHeight) / this.dataGridView1.Rows.Count;
      foreach (DataGridViewRow row in (IEnumerable) this.dataGridView1.Rows)
        row.Height = num;
    }
    this.dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
    this.dataGridView1.RowHeadersVisible = false;
  }

  private void GetMaxGroupAndNo(string date, out int maxGroup, out int maxNo)
  {
    maxGroup = 0;
    maxNo = 0;
    string commandText1 = "SELECT MAX(GroupNo) FROM Participants WHERE Date = @inputDate";
    string commandText2 = "SELECT MAX(No) FROM Participants WHERE Date = @inputDate";
    try
    {
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand(commandText1, this.conn))
      {
        sqLiteCommand.Parameters.AddWithValue("@inputDate", (object) date);
        object obj = sqLiteCommand.ExecuteScalar();
        maxGroup = obj != DBNull.Value ? Convert.ToInt32(obj) : 0;
      }
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand(commandText2, this.conn))
      {
        sqLiteCommand.Parameters.AddWithValue("@inputDate", (object) date);
        object obj = sqLiteCommand.ExecuteScalar();
        maxNo = obj != DBNull.Value ? Convert.ToInt32(obj) : 0;
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while searching GroupNo/No: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void AddParticipant(
    string name,
    string id,
    string rank,
    string unit,
    string date,
    int? selectedNo = null)
  {
    try
    {
      int num1;
      int num2;
      if (selectedNo.HasValue)
      {
        num1 = selectedNo.Value + 1;
        using (SQLiteCommand sqLiteCommand = new SQLiteCommand("\r\n            UPDATE Participants \r\n            SET No = No + 1 \r\n            WHERE No >= @newNo AND Date = @date", this.conn))
        {
          sqLiteCommand.Parameters.AddWithValue("@newNo", (object) num1);
          sqLiteCommand.Parameters.AddWithValue("@date", (object) date);
          sqLiteCommand.ExecuteNonQuery();
        }
        num2 = (num1 - 1) / 4 + 1;
      }
      else
      {
        int int32;
        using (SQLiteCommand sqLiteCommand = new SQLiteCommand("SELECT COUNT(*) FROM Participants WHERE Date = @date", this.conn))
        {
          sqLiteCommand.Parameters.AddWithValue("@date", (object) date);
          int32 = Convert.ToInt32(sqLiteCommand.ExecuteScalar());
        }
        num1 = int32 + 1;
        num2 = (num1 - 1) / 4 + 1;
      }
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand("\r\n        INSERT INTO Participants (GroupNo, No, Name, ID, Rank, Unit, Date, \r\n                                  Score1, Score2, Score3, Score4, Score5, \r\n                                  Score6, Score7, Score8, Score9, Score10,\r\n                                  Score11, Score12, Score13, Score14, Score15, \r\n                                  Score16, Score17, Score18, Score19, Score20, Total) \r\n        VALUES (@groupNo, @no, @name, @id, @rank, @unit, @date,\r\n                0, 0, 0, 0, 0, 0, 0, 0, 0, 0,\r\n                0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)", this.conn))
      {
        sqLiteCommand.Parameters.AddWithValue("@groupNo", (object) num2);
        sqLiteCommand.Parameters.AddWithValue("@no", (object) num1);
        sqLiteCommand.Parameters.AddWithValue("@name", (object) name);
        sqLiteCommand.Parameters.AddWithValue("@id", (object) id);
        sqLiteCommand.Parameters.AddWithValue("@rank", (object) rank);
        sqLiteCommand.Parameters.AddWithValue("@unit", (object) unit);
        sqLiteCommand.Parameters.AddWithValue("@date", (object) date);
        sqLiteCommand.ExecuteNonQuery();
      }
      this.ReorderNoAndGroup(this.txtDate.Text);
      int num3 = (int) MessageBox.Show("Participant added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while adding Participant: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private async void StartListening()
  {
    while (this.isRunning)
    {
      try
      {
        TcpClient client = await this.server.AcceptTcpClientAsync();
        this.LogMessage("Client connected!");
        this.ProcessClient(client);
        client = (TcpClient) null;
      }
      catch (Exception ex)
      {
        this.LogMessage("Error: " + ex.Message);
      }
    }
  }

  private void LogMessage(string message)
  {
    this.txtLog.Invoke((Delegate) (() => this.txtLog.AppendText(message + Environment.NewLine)));
  }

  private void addButton_Click(object sender, EventArgs e)
  {
    try
    {
      string name = this.txtName.Text.Trim();
      string id = this.txtID.Text.Trim();
      string rank = this.txtRank.Text.Trim();
      string unit = this.txtUnit.Text.Trim();
      string date = this.txtDate.Text.Trim();
      if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(rank) || string.IsNullOrEmpty(unit))
      {
        int num = (int) MessageBox.Show("Please fill in all fields.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        return;
      }
      if (this.dataGridView1.Rows.Count == 0)
        this.AddParticipant(name, id, rank, unit, date);
      else if (this.dataGridView1.SelectedRows.Count > 0)
      {
        int int32 = Convert.ToInt32(this.dataGridView1.SelectedRows[0].Cells["No"].Value);
        this.AddParticipant(name, id, rank, unit, date, new int?(int32));
      }
      else
      {
        int num1 = (int) MessageBox.Show("Please select a position to add.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while adding Participant: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
    this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
  }

  private int GetMaxGroupNo(string date)
  {
    SQLiteCommand sqLiteCommand = new SQLiteCommand("SELECT MAX(GroupNo) FROM Participants WHERE Date = @date", this.conn);
    sqLiteCommand.Parameters.AddWithValue("@date", (object) date);
    object obj = sqLiteCommand.ExecuteScalar();
    return obj != DBNull.Value ? Convert.ToInt32(obj) : 1;
  }

  private void updateButton_Click(object sender, EventArgs e)
  {
    try
    {
      if (this.dataGridView1.SelectedRows.Count == 0)
      {
        int num1 = (int) MessageBox.Show("Please select an item to edit.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
      }
      else
      {
        int int32 = Convert.ToInt32(this.dataGridView1.SelectedRows[0].Cells["No"].Value);
        string str1 = this.txtName.Text.Trim();
        string str2 = this.txtID.Text.Trim();
        string str3 = this.txtRank.Text.Trim();
        string str4 = this.txtUnit.Text.Trim();
        string str5 = this.txtDate.Text.Trim();
        if (string.IsNullOrEmpty(str1) || string.IsNullOrEmpty(str2) || string.IsNullOrEmpty(str3) || string.IsNullOrEmpty(str4))
        {
          int num2 = (int) MessageBox.Show("Please fill in all fields.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
        }
        else
        {
          using (SQLiteCommand sqLiteCommand = new SQLiteCommand("UPDATE Participants SET Name = @name, ID = @id, Rank = @rank, Unit = @unit WHERE No = @no AND Date = @date", this.conn))
          {
            sqLiteCommand.Parameters.AddWithValue("@name", (object) str1);
            sqLiteCommand.Parameters.AddWithValue("@id", (object) str2);
            sqLiteCommand.Parameters.AddWithValue("@rank", (object) str3);
            sqLiteCommand.Parameters.AddWithValue("@unit", (object) str4);
            sqLiteCommand.Parameters.AddWithValue("@no", (object) int32);
            sqLiteCommand.Parameters.AddWithValue("@date", (object) str5);
            sqLiteCommand.ExecuteNonQuery();
          }
          int num3 = (int) MessageBox.Show("Modification completed successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
          this.LoadFilteredDataFromDatabase();
          this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
        }
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while editing: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void ReorderNoAndGroup(string date)
  {
    try
    {
      using (SQLiteCommand sqLiteCommand = new SQLiteCommand("\r\n            WITH Reordered AS (\r\n                SELECT \r\n                    ROW_NUMBER() OVER (ORDER BY No) AS NewNo,\r\n                    (ROW_NUMBER() OVER (ORDER BY No) - 1) / 4 + 1 AS NewGroupNo,\r\n                    rowid AS OriginalRowId\r\n                FROM Participants\r\n                WHERE Date = @inputDate\r\n            )\r\n            UPDATE Participants\r\n            SET \r\n                No = (SELECT NewNo FROM Reordered WHERE Participants.rowid = Reordered.OriginalRowId),\r\n                GroupNo = (SELECT NewGroupNo FROM Reordered WHERE Participants.rowid = Reordered.OriginalRowId)\r\n            WHERE Date = @inputDate\r\n        ", this.conn))
      {
        sqLiteCommand.Parameters.AddWithValue("@inputDate", (object) date);
        sqLiteCommand.ExecuteNonQuery();
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while reordering No and GroupNo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void deleteButton_Click(object sender, EventArgs e)
  {
    try
    {
      if (this.dataGridView1.SelectedRows.Count == 0)
      {
        int num1 = (int) MessageBox.Show("Please select an item to delete.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
      }
      else
      {
        int int32 = Convert.ToInt32(this.dataGridView1.SelectedRows[0].Cells["No"].Value);
        using (SQLiteCommand sqLiteCommand = new SQLiteCommand("DELETE FROM Participants WHERE No = @no AND Date = @date", this.conn))
        {
          sqLiteCommand.Parameters.AddWithValue("@no", (object) int32);
          sqLiteCommand.Parameters.AddWithValue("@date", (object) this.txtDate.Text.Trim());
          sqLiteCommand.ExecuteNonQuery();
        }
        this.ReorderNoAndGroup(this.txtDate.Text);
        this.LoadFilteredDataFromDatabase();
        this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
        int num2 = (int) MessageBox.Show("Deletion completed successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while deleting: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void loadButton_Click(object sender, EventArgs e)
  {
    this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
  }

  private void button1_Click(object sender, EventArgs e)
  {
    try
    {
      string zoneA = Settings.Default.ZONE_A;
      ProcessStartInfo startInfo = new ProcessStartInfo()
      {
        FileName = zoneA,
        UseShellExecute = false,
        RedirectStandardInput = false,
        RedirectStandardOutput = false,
        RedirectStandardError = false,
        CreateNoWindow = true,
        WorkingDirectory = Path.GetDirectoryName(zoneA)
      };
      foreach (DictionaryEntry environmentVariable in Environment.GetEnvironmentVariables())
        startInfo.EnvironmentVariables[environmentVariable.Key.ToString()] = environmentVariable.Value.ToString();
      Process.Start(startInfo);
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error: " + ex.Message);
    }
  }

  private void button3_Click(object sender, EventArgs e)
  {
    if (this.server != null)
    {
      this.isRunning = false;
      this.server.Stop();
      this.LogMessage("Server stopped.");
    }
    Application.Exit();
  }

  private void Form1_Load(object sender, EventArgs e)
  {
    int port = 5100;
    this.server = new TcpListener(IPAddress.Any, port);
    this.server.Start();
    this.isRunning = true;
    this.LogMessage($"Server started on port {port}");
    this.StartListening();
    this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
  }

  private void dataGridView1_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
  {
    try
    {
      int result;
      if (this.dataGridView1.Rows[e.RowIndex].Cells["GroupNo"].Value == null || !int.TryParse(this.dataGridView1.Rows[e.RowIndex].Cells["GroupNo"].Value.ToString(), out result))
        return;
      switch (result % 3)
      {
        case 0:
          this.dataGridView1.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.LightCoral;
          break;
        case 1:
          this.dataGridView1.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.LightGreen;
          break;
        case 2:
          this.dataGridView1.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.LightBlue;
          break;
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("RowPrePaint Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void dataGridView1_Scroll(object sender, ScrollEventArgs e)
  {
  }

  private void SetupScrollEvent()
  {
    VScrollBar vscrollBar = this.dataGridView1.Controls.OfType<VScrollBar>().FirstOrDefault<VScrollBar>();
    if (vscrollBar == null)
      return;
    vscrollBar.ValueChanged += new EventHandler(this.VerticalScrollBar_ValueChanged);
  }

  private void VerticalScrollBar_ValueChanged(object sender, EventArgs e)
  {
    if (!(sender is VScrollBar vscrollBar))
      return;
    int num1 = vscrollBar.Value;
    int num2 = vscrollBar.Maximum - vscrollBar.LargeChange + 1;
    if (num1 == 0 && this.currentGroupStart > 1)
    {
      this.currentGroupStart = Math.Max(1, this.currentGroupStart - this.groupsPerPage);
      this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
    }
    if (num1 >= num2)
    {
      this.currentGroupStart += this.groupsPerPage;
      this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
    }
  }

  private int GetMaxGroup()
  {
    try
    {
      return this.allData.AsEnumerable().Where<DataRow>((System.Func<DataRow, bool>) (row => !row.IsNull("GroupNo") && int.TryParse(row["GroupNo"].ToString(), out int _))).Max<DataRow>((System.Func<DataRow, int>) (row => Convert.ToInt32(row["GroupNo"])));
    }
    catch (InvalidOperationException ex)
    {
      return 0;
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while calculating GroupNo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
      return 0;
    }
  }

  private void btnNext_Click(object sender, EventArgs e)
  {
    if (this.currentGroupStart + this.groupsPerPage <= this.GetMaxGroup())
    {
      this.currentGroupStart += this.groupsPerPage;
      this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
    }
    else
    {
      int num = (int) MessageBox.Show("There are no more groups.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
    }
    foreach (DataRow row in (InternalDataCollectionBase) this.allData.Rows)
      Console.WriteLine($"GroupNo: {row["GroupNo"]}, No: {row["No"]}, Name: {row["Name"]}, Date: {row["Date"]}");
  }

  private void btnPrevious_Click(object sender, EventArgs e)
  {
    if (this.currentGroupStart > 1)
    {
      this.currentGroupStart = Math.Max(1, this.currentGroupStart - this.groupsPerPage);
      this.LoadDataToGrid(this.currentGroupStart, this.groupsPerPage);
    }
    else
    {
      int num = (int) MessageBox.Show("There is no previous group.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
    }
    foreach (DataRow row in (InternalDataCollectionBase) this.allData.Rows)
      Console.WriteLine($"GroupNo: {row["GroupNo"]}, No: {row["No"]}, Name: {row["Name"]}, Date: {row["Date"]}");
  }

  private void UpdateTotalCount(DataTable aaa) => this.txtNum.Text = (aaa?.Rows.Count ?? 0).ToString();

  private void LoadDataToGrid(int startGroup)
  {
    if (this.allData == null || this.allData.Rows.Count == 0)
    {
      this.dataGridView1.DataSource = (object) null;
      this.UpdateTotalCount(this.allData);
    }
    else
    {
      try
      {
        int num1 = startGroup + 2;
        DataRow[] source = this.allData.Select($"GroupNo >= {startGroup} AND GroupNo <= {num1}");
        DataTable dataTable = source.Length != 0 ? ((IEnumerable<DataRow>) source).CopyToDataTable<DataRow>() : this.allData.Clone();
        int num2 = 12 - dataTable.Rows.Count;
        for (int index = 0; index < num2; ++index)
        {
          DataRow row = dataTable.NewRow();
          dataTable.Rows.Add(row);
        }
        this.dataGridView1.DataSource = (object) dataTable;
        this.UpdateTotalCount(this.allData);
        this.AdjustDataGridViewStyle();
      }
      catch (Exception ex)
      {
        int num = (int) MessageBox.Show("Error occurred while loading data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
      }
    }
  }

  private void btnSerch_Click(object sender, EventArgs e)
  {
    try
    {
      string date = this.txtDate.Text.Trim();
      if (string.IsNullOrEmpty(date))
      {
        int num = (int) MessageBox.Show("Please enter the date to search.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
      }
      else
      {
        this.LoadFilteredDataFromDatabase(date);
        this.currentGroupStart = 1;
        this.LoadDataToGrid(this.currentGroupStart);
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while searching: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void pictureBox2_Click(object sender, EventArgs e)
  {
    this.txtLog.Visible = !this.txtLog.Visible;
  }

  private void printButton_Click(object sender, EventArgs e)
  {
    this.LoadPrintData(this.txtDate.Text.Trim());
    this.currentPrintRowIndex = 0;
    PrintPreviewDialog printPreviewDialog = new PrintPreviewDialog();
    printPreviewDialog.Document = this.printDocument;
    this.printDocument.DefaultPageSettings.Landscape = true;
    printPreviewDialog.Width = 800;
    printPreviewDialog.Height = 600;
    if (printPreviewDialog.ShowDialog() != DialogResult.OK)
      return;
    this.printDocument.Print();
  }

  private void LoadPrintData(string date)
  {
    try
    {
      using (SQLiteCommand cmd = new SQLiteCommand("SELECT * FROM Participants WHERE Date = @date ORDER BY No", this.conn))
      {
        cmd.Parameters.AddWithValue("@date", (object) date);
        using (SQLiteDataAdapter sqLiteDataAdapter = new SQLiteDataAdapter(cmd))
        {
          this.printData = new DataTable();
          sqLiteDataAdapter.Fill(this.printData);
          for (int index = 1; index <= 20; ++index)
          {
            if (this.printData.Columns.Contains("Score" + index.ToString()) && !this.printData.Columns.Contains("S" + index.ToString()))
              this.printData.Columns["Score" + index.ToString()].ColumnName = "S" + index.ToString();
          }
        }
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error occurred while loading data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
  {
    try
    {
      if (this.currentPrintRowIndex == 0)
        this.LoadPrintData(this.txtDate.Text.Trim());
      if (this.printData == null || this.printData.Rows.Count == 0)
      {
        e.HasMorePages = false;
      }
      else
      {
        e.PageSettings.Landscape = true;
        if (this.printData == null || this.printData.Rows.Count == 0)
        {
          int num1 = (int) MessageBox.Show("No data available for printing.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
        }
        else
        {
          int height1 = 25;
          int x1 = 20;
          int y1 = 20;
          Rectangle marginBounds = e.MarginBounds;
          int right = marginBounds.Right;
          bool flag = false;
          Font font1 = new Font("Arial", 16f, FontStyle.Bold);
          Font font2 = new Font("Arial", 9f, FontStyle.Bold);
          Font font3 = new Font("Arial", 8f);
          Pen pen = new Pen(Color.Black);
          string str1 = "Shooting Result";
          e.Graphics.DrawString(str1, font1, Brushes.Black, (float) x1, (float) y1);
          int num2 = y1;
          SizeF sizeF1 = e.Graphics.MeasureString(str1, font1);
          int num3 = (int) sizeF1.Height + 10;
          int y2 = num2 + num3;
          string str2 = "Date: " + this.txtDate.Text;
          string str3 = "Unit: " + this.txtUnit.Text;
          string str4 = "Trainees: " + this.txtNum.Text;
          e.Graphics.DrawString(str2, font2, Brushes.Black, (float) x1, (float) y2);
          int num4 = y2;
          sizeF1 = e.Graphics.MeasureString(str2, font2);
          int height2 = (int) sizeF1.Height;
          int y3 = num4 + height2;
          e.Graphics.DrawString(str3, font2, Brushes.Black, (float) x1, (float) y3);
          int num5 = y3;
          sizeF1 = e.Graphics.MeasureString(str3, font2);
          int height3 = (int) sizeF1.Height;
          int y4 = num5 + height3;
          e.Graphics.DrawString(str4, font2, Brushes.Black, (float) x1, (float) y4);
          int num6 = y4;
          sizeF1 = e.Graphics.MeasureString(str4, font2);
          int num7 = (int) sizeF1.Height + 20;
          int num8 = num6 + num7;
          if (this.printData.Columns.Count > 0)
          {
            int num9 = Math.Max((right - x1) / this.printData.Columns.Count, 50);
            int num10 = 30;
            int x2 = x1;
            int y5 = num8;
            for (int index = 0; index < this.printData.Columns.Count; ++index)
            {
              string columnName = this.printData.Columns[index].ColumnName;
              int width = columnName.StartsWith("S") ? num10 : num9;
              Rectangle rectangle = new Rectangle(x2, y5, width, height1);
              e.Graphics.FillRectangle(Brushes.LightGray, rectangle);
              e.Graphics.DrawRectangle(pen, rectangle);
              e.Graphics.DrawString(columnName, font2, Brushes.Black, (RectangleF) rectangle, new StringFormat()
              {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
              });
              x2 += width;
            }
            int y6 = y5 + height1;
            while (this.currentPrintRowIndex < this.printData.Rows.Count)
            {
              DataRow row = this.printData.Rows[this.currentPrintRowIndex];
              int x3 = x1;
              for (int index = 0; index < this.printData.Columns.Count; ++index)
              {
                string s = row[index]?.ToString() ?? string.Empty;
                int width = this.printData.Columns[index].ColumnName.StartsWith("S") ? num10 : num9;
                Rectangle rectangle = new Rectangle(x3, y6, width, height1);
                e.Graphics.DrawRectangle(pen, rectangle);
                e.Graphics.DrawString(s, font3, Brushes.Black, (RectangleF) rectangle, new StringFormat()
                {
                  Alignment = StringAlignment.Center,
                  LineAlignment = StringAlignment.Center
                });
                x3 += width;
              }
              y6 += height1;
              ++this.currentPrintRowIndex;
              int num11 = y6 + height1;
              marginBounds = e.MarginBounds;
              int num12 = marginBounds.Bottom - 30;
              if (num11 > num12)
              {
                flag = true;
                break;
              }
            }
            int num13 = !flag ? 0 : (this.currentPrintRowIndex < this.printData.Rows.Count ? 1 : 0);
            e.HasMorePages = num13 != 0;
            double currentPrintRowIndex = (double) this.currentPrintRowIndex;
            marginBounds = e.MarginBounds;
            double num14 = (double) (marginBounds.Height / height1);
            int num15 = (int) Math.Ceiling(currentPrintRowIndex / num14);
            if (num15 > 1 | flag)
            {
              int num16 = (this.currentPrintRowIndex + this.printData.Rows.Count - 1) / this.printData.Rows.Count + 1;
              string text = "Page " + num15.ToString();
              SizeF sizeF2 = e.Graphics.MeasureString(text, font2);
              Graphics graphics = e.Graphics;
              string s = text;
              Font font4 = font2;
              Brush black = Brushes.Black;
              marginBounds = e.MarginBounds;
              double x4 = (double) marginBounds.Right - (double) sizeF2.Width;
              marginBounds = e.MarginBounds;
              double y7 = (double) (marginBounds.Bottom + 40);
              graphics.DrawString(s, font4, black, (float) x4, (float) y7);
            }
          }
          if (this.currentPrintRowIndex < this.printData.Rows.Count)
            return;
          this.currentPrintRowIndex = 0;
        }
      }
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Printing Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Hand);
    }
  }

  private void txtNum_TextChanged(object sender, EventArgs e)
  {
  }

  private void imageButton7_Click(object sender, EventArgs e)
  {
    try
    {
      string zoneB = Settings.Default.ZONE_B;
      ProcessStartInfo startInfo = new ProcessStartInfo()
      {
        FileName = zoneB,
        UseShellExecute = false,
        RedirectStandardInput = false,
        RedirectStandardOutput = false,
        RedirectStandardError = false,
        CreateNoWindow = true,
        WorkingDirectory = Path.GetDirectoryName(zoneB)
      };
      foreach (DictionaryEntry environmentVariable in Environment.GetEnvironmentVariables())
        startInfo.EnvironmentVariables[environmentVariable.Key.ToString()] = environmentVariable.Value.ToString();
      Process.Start(startInfo);
    }
    catch (Exception ex)
    {
      int num = (int) MessageBox.Show("Error: " + ex.Message);
    }
  }

  protected override void Dispose(bool disposing)
  {
    if (disposing && this.components != null)
      this.components.Dispose();
    base.Dispose(disposing);
  }

  private void InitializeComponent()
  {
    ComponentResourceManager componentResourceManager = new ComponentResourceManager(typeof (Form1));
    this.dataGridView1 = new DataGridView();
    this.txtName = new TextBox();
    this.txtID = new TextBox();
    this.txtRank = new TextBox();
    this.txtLog = new TextBox();
    this.txtUnit = new TextBox();
    this.txtNum = new TextBox();
    this.txtDate = new TextBox();
    this.pictureBox2 = new PictureBox();
    this.addButton = new ImageButton();
    this.panel1 = new Panel();
    this.imageButton7 = new ImageButton();
    this.imageButton6 = new ImageButton();
    this.printButton = new ImageButton();
    this.imageButton2 = new ImageButton();
    this.imageButton1 = new ImageButton();
    this.updateButton0 = new ImageButton();
    this.imageButton3 = new ImageButton();
    this.imageButton4 = new ImageButton();
    this.imageButton5 = new ImageButton();
    ((ISupportInitialize) this.dataGridView1).BeginInit();
    ((ISupportInitialize) this.pictureBox2).BeginInit();
    this.panel1.SuspendLayout();
    this.SuspendLayout();
    this.dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
    this.dataGridView1.Location = new Point(81, 165);
    this.dataGridView1.Name = "dataGridView1";
    this.dataGridView1.ReadOnly = true;
    this.dataGridView1.RowTemplate.Height = 23;
    this.dataGridView1.ScrollBars = ScrollBars.None;
    this.dataGridView1.Size = new Size(1757, 635);
    this.dataGridView1.TabIndex = 0;
    this.dataGridView1.RowPrePaint += new DataGridViewRowPrePaintEventHandler(this.dataGridView1_RowPrePaint);
    this.dataGridView1.Scroll += new ScrollEventHandler(this.dataGridView1_Scroll);
    this.dataGridView1.SelectionChanged += new EventHandler(this.dataGridView1_SelectionChanged);
    this.txtName.Font = new Font("Microsoft Sans Serif", 27.75f);
    this.txtName.Location = new Point(86, 885);
    this.txtName.Name = "txtName";
    this.txtName.Size = new Size(344, 49);
    this.txtName.TabIndex = 5;
    this.txtID.Font = new Font("Microsoft Sans Serif", 27.75f, FontStyle.Regular, GraphicsUnit.Point, (byte) 129);
    this.txtID.Location = new Point(463, 885);
    this.txtID.Name = "txtID";
    this.txtID.Size = new Size(340, 49);
    this.txtID.TabIndex = 6;
    this.txtRank.Font = new Font("Microsoft Sans Serif", 27.75f);
    this.txtRank.Location = new Point(838, 885);
    this.txtRank.Name = "txtRank";
    this.txtRank.Size = new Size(259, 49);
    this.txtRank.TabIndex = 7;
    this.txtLog.Location = new Point(1292, 165);
    this.txtLog.Multiline = true;
    this.txtLog.Name = "txtLog";
    this.txtLog.ScrollBars = ScrollBars.Both;
    this.txtLog.Size = new Size(546, 437);
    this.txtLog.TabIndex = 15;
    this.txtLog.Visible = false;
    this.txtUnit.Font = new Font("Microsoft Sans Serif", 27.75f);
    this.txtUnit.Location = new Point(867, 74);
    this.txtUnit.Name = "txtUnit";
    this.txtUnit.Size = new Size(275, 49);
    this.txtUnit.TabIndex = 19;
    this.txtNum.Font = new Font("Microsoft Sans Serif", 27.75f);
    this.txtNum.Location = new Point(1513, 74);
    this.txtNum.Name = "txtNum";
    this.txtNum.Size = new Size(226, 49);
    this.txtNum.TabIndex = 20;
    this.txtNum.TextChanged += new EventHandler(this.txtNum_TextChanged);
    this.txtDate.Font = new Font("Microsoft Sans Serif", 27.75f);
    this.txtDate.Location = new Point(290, 74);
    this.txtDate.Name = "txtDate";
    this.txtDate.Size = new Size(266, 49);
    this.txtDate.TabIndex = 21;
    this.pictureBox2.BackColor = Color.Transparent;
    this.pictureBox2.Location = new Point(1808, 12);
    this.pictureBox2.Name = "pictureBox2";
    this.pictureBox2.Size = new Size(100, 50);
    this.pictureBox2.TabIndex = 26;
    this.pictureBox2.TabStop = false;
    this.pictureBox2.Click += new EventHandler(this.pictureBox2_Click);
    this.addButton.BackColor = Color.Transparent;
    this.addButton.FlatAppearance.BorderSize = 0;
    this.addButton.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.addButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.addButton.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.addButton.FlatStyle = FlatStyle.Flat;
    this.addButton.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.addButton.Image = (Image) Resources.btn_s_up;
    this.addButton.ImageCommon = (Image) Resources.btn_s_up;
    this.addButton.ImageDown = (Image) Resources.btn_s_down;
    this.addButton.Location = new Point(35, 3);
    this.addButton.Name = "addButton";
    this.addButton.Size = new Size(198, 108);
    this.addButton.TabIndex = 114;
    this.addButton.Text = "ADD";
    this.addButton.UseVisualStyleBackColor = false;
    this.addButton.Click += new EventHandler(this.addButton_Click);
    this.panel1.BackgroundImage = (Image) componentResourceManager.GetObject("panel1.BackgroundImage");
    this.panel1.Controls.Add((Control) this.imageButton7);
    this.panel1.Controls.Add((Control) this.imageButton6);
    this.panel1.Controls.Add((Control) this.printButton);
    this.panel1.Controls.Add((Control) this.imageButton2);
    this.panel1.Controls.Add((Control) this.imageButton1);
    this.panel1.Controls.Add((Control) this.updateButton0);
    this.panel1.Controls.Add((Control) this.addButton);
    this.panel1.Location = new Point(1122, 806);
    this.panel1.Name = "panel1";
    this.panel1.Size = new Size(716, 269);
    this.panel1.TabIndex = 115;
    this.imageButton7.BackColor = Color.Transparent;
    this.imageButton7.FlatAppearance.BorderSize = 0;
    this.imageButton7.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton7.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton7.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton7.FlatStyle = FlatStyle.Flat;
    this.imageButton7.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.imageButton7.Image = (Image) Resources.btn_s_up;
    this.imageButton7.ImageCommon = (Image) Resources.btn_s_up;
    this.imageButton7.ImageDown = (Image) Resources.btn_s_down;
    this.imageButton7.Location = new Point(239, 136);
    this.imageButton7.Name = "imageButton7";
    this.imageButton7.Size = new Size(198, 108);
    this.imageButton7.TabIndex = 122;
    this.imageButton7.Text = "ZONE B";
    this.imageButton7.UseVisualStyleBackColor = false;
    this.imageButton7.Click += new EventHandler(this.imageButton7_Click);
    this.imageButton6.BackColor = Color.Transparent;
    this.imageButton6.FlatAppearance.BorderSize = 0;
    this.imageButton6.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton6.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton6.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton6.FlatStyle = FlatStyle.Flat;
    this.imageButton6.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.imageButton6.Image = (Image) Resources.btn_s_up;
    this.imageButton6.ImageCommon = (Image) Resources.btn_s_up;
    this.imageButton6.ImageDown = (Image) Resources.btn_s_down;
    this.imageButton6.Location = new Point(35, 136);
    this.imageButton6.Name = "imageButton6";
    this.imageButton6.Size = new Size(198, 108);
    this.imageButton6.TabIndex = 121;
    this.imageButton6.Text = "ZONE A";
    this.imageButton6.UseVisualStyleBackColor = false;
    this.imageButton6.Click += new EventHandler(this.button1_Click);
    this.printButton.BackColor = Color.Transparent;
    this.printButton.FlatAppearance.BorderSize = 0;
    this.printButton.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.printButton.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.printButton.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.printButton.FlatStyle = FlatStyle.Flat;
    this.printButton.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.printButton.Image = (Image) Resources.btn_ss_up;
    this.printButton.ImageCommon = (Image) Resources.btn_ss_up;
    this.printButton.ImageDown = (Image) Resources.btn_ss_down;
    this.printButton.Location = new Point(483, 119);
    this.printButton.Name = "printButton";
    this.printButton.Size = new Size(168, 60);
    this.printButton.TabIndex = 120;
    this.printButton.Text = "Print";
    this.printButton.UseVisualStyleBackColor = false;
    this.printButton.Click += new EventHandler(this.printButton_Click);
    this.imageButton2.BackColor = Color.Transparent;
    this.imageButton2.FlatAppearance.BorderSize = 0;
    this.imageButton2.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton2.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton2.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton2.FlatStyle = FlatStyle.Flat;
    this.imageButton2.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.imageButton2.Image = (Image) Resources.btn_ss_up;
    this.imageButton2.ImageCommon = (Image) Resources.btn_ss_up;
    this.imageButton2.ImageDown = (Image) Resources.btn_ss_down;
    this.imageButton2.Location = new Point(483, 185);
    this.imageButton2.Name = "imageButton2";
    this.imageButton2.Size = new Size(168, 60);
    this.imageButton2.TabIndex = 119;
    this.imageButton2.Text = "EXIT";
    this.imageButton2.UseVisualStyleBackColor = false;
    this.imageButton2.Click += new EventHandler(this.button3_Click);
    this.imageButton1.BackColor = Color.Transparent;
    this.imageButton1.FlatAppearance.BorderSize = 0;
    this.imageButton1.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton1.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton1.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton1.FlatStyle = FlatStyle.Flat;
    this.imageButton1.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.imageButton1.Image = (Image) Resources.btn_s_up;
    this.imageButton1.ImageCommon = (Image) Resources.btn_s_up;
    this.imageButton1.ImageDown = (Image) Resources.btn_s_down;
    this.imageButton1.Location = new Point(453, 5);
    this.imageButton1.Name = "imageButton1";
    this.imageButton1.Size = new Size(198, 108);
    this.imageButton1.TabIndex = 117;
    this.imageButton1.Text = "DELETE";
    this.imageButton1.UseVisualStyleBackColor = false;
    this.imageButton1.Click += new EventHandler(this.deleteButton_Click);
    this.updateButton0.BackColor = Color.Transparent;
    this.updateButton0.FlatAppearance.BorderSize = 0;
    this.updateButton0.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.updateButton0.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.updateButton0.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.updateButton0.FlatStyle = FlatStyle.Flat;
    this.updateButton0.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.updateButton0.Image = (Image) Resources.btn_s_up;
    this.updateButton0.ImageCommon = (Image) Resources.btn_s_up;
    this.updateButton0.ImageDown = (Image) Resources.btn_s_down;
    this.updateButton0.Location = new Point(245, 3);
    this.updateButton0.Name = "updateButton0";
    this.updateButton0.Size = new Size(198, 108);
    this.updateButton0.TabIndex = 115;
    this.updateButton0.Text = "UPDATE";
    this.updateButton0.UseVisualStyleBackColor = false;
    this.updateButton0.Click += new EventHandler(this.updateButton_Click);
    this.imageButton3.BackColor = Color.Transparent;
    this.imageButton3.FlatAppearance.BorderSize = 0;
    this.imageButton3.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton3.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton3.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton3.FlatStyle = FlatStyle.Flat;
    this.imageButton3.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.imageButton3.Image = (Image) Resources.btn_s_up;
    this.imageButton3.ImageCommon = (Image) Resources.btn_s_up;
    this.imageButton3.ImageDown = (Image) Resources.btn_s_down;
    this.imageButton3.Location = new Point(662, 961);
    this.imageButton3.Name = "imageButton3";
    this.imageButton3.Size = new Size(198, 108);
    this.imageButton3.TabIndex = 116;
    this.imageButton3.Text = "<<<";
    this.imageButton3.UseVisualStyleBackColor = false;
    this.imageButton3.Click += new EventHandler(this.btnPrevious_Click);
    this.imageButton4.BackColor = Color.Transparent;
    this.imageButton4.FlatAppearance.BorderSize = 0;
    this.imageButton4.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton4.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton4.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton4.FlatStyle = FlatStyle.Flat;
    this.imageButton4.Font = new Font("맑은 고딕", 24f, FontStyle.Bold, GraphicsUnit.Point, (byte) 129);
    this.imageButton4.Image = (Image) Resources.btn_s_up;
    this.imageButton4.ImageCommon = (Image) Resources.btn_s_up;
    this.imageButton4.ImageDown = (Image) Resources.btn_s_down;
    this.imageButton4.Location = new Point(902, 962);
    this.imageButton4.Name = "imageButton4";
    this.imageButton4.Size = new Size(198, 108);
    this.imageButton4.TabIndex = 120;
    this.imageButton4.Text = ">>>";
    this.imageButton4.UseVisualStyleBackColor = false;
    this.imageButton4.Click += new EventHandler(this.btnNext_Click);
    this.imageButton5.BackColor = Color.Transparent;
    this.imageButton5.FlatAppearance.BorderSize = 0;
    this.imageButton5.FlatAppearance.CheckedBackColor = Color.Transparent;
    this.imageButton5.FlatAppearance.MouseDownBackColor = Color.Transparent;
    this.imageButton5.FlatAppearance.MouseOverBackColor = Color.Transparent;
    this.imageButton5.FlatStyle = FlatStyle.Flat;
    this.imageButton5.Font = new Font("맑은 고딕", 19f, FontStyle.Bold);
    this.imageButton5.Image = (Image) Resources.btn_ss_up;
    this.imageButton5.ImageCommon = (Image) Resources.btn_ss_up;
    this.imageButton5.ImageDown = (Image) Resources.btn_s_down;
    this.imageButton5.Location = new Point(582, 68);
    this.imageButton5.Name = "imageButton5";
    this.imageButton5.Size = new Size(126, 60);
    this.imageButton5.TabIndex = 121;
    this.imageButton5.Text = "Search";
    this.imageButton5.UseVisualStyleBackColor = false;
    this.imageButton5.Click += new EventHandler(this.btnSerch_Click);
    this.AutoScaleMode = AutoScaleMode.None;
    this.BackgroundImage = (Image) componentResourceManager.GetObject("$this.BackgroundImage");
    this.BackgroundImageLayout = ImageLayout.Stretch;
    this.ClientSize = new Size(1920, 1080);
    this.Controls.Add((Control) this.imageButton5);
    this.Controls.Add((Control) this.imageButton4);
    this.Controls.Add((Control) this.imageButton3);
    this.Controls.Add((Control) this.panel1);
    this.Controls.Add((Control) this.txtLog);
    this.Controls.Add((Control) this.pictureBox2);
    this.Controls.Add((Control) this.txtDate);
    this.Controls.Add((Control) this.txtNum);
    this.Controls.Add((Control) this.txtUnit);
    this.Controls.Add((Control) this.txtRank);
    this.Controls.Add((Control) this.txtID);
    this.Controls.Add((Control) this.txtName);
    this.Controls.Add((Control) this.dataGridView1);
    this.DoubleBuffered = true;
    this.FormBorderStyle = FormBorderStyle.None;
    this.Name = nameof (Form1);
    this.SizeGripStyle = SizeGripStyle.Show;
    this.StartPosition = FormStartPosition.Manual;
    this.Load += new EventHandler(this.Form1_Load);
    ((ISupportInitialize) this.dataGridView1).EndInit();
    ((ISupportInitialize) this.pictureBox2).EndInit();
    this.panel1.ResumeLayout(false);
    this.ResumeLayout(false);
    this.PerformLayout();
  }
}

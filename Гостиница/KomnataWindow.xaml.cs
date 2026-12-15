using System;
using System.Linq;
using System.Windows;

namespace Гостиница
{
    public partial class KomnataWindow : Window
    {
        private ТестEntities db;
        private Комнаты room;
        private Service main;
        public KomnataWindow(Service mainWindow, ТестEntities context, Комнаты existing = null)
        {
            InitializeComponent();
            db = context;
            main = mainWindow;
            room = existing;

            var statuses = db.СтатусыКомнат.Select(s => new { s.Id, s.Наименование }).ToList();
            StatusBox.ItemsSource = statuses;
            StatusBox.DisplayMemberPath = "Наименование";
            StatusBox.SelectedValuePath = "Id";

            if (room != null)
            {
                RoomNumberBox.Text = room.RoomNumber;
                FloorBox.Text = room.Floor.ToString();
                CapacityBox.Text = room.Capacity?.ToString() ?? string.Empty;
                StatusBox.SelectedValue = room.StatusId;
                DescriptionBox.Text = room.Description;
            }

        }

        private void FloorInc_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(FloorBox.Text, out int v)) v = 0;
            v++;
            FloorBox.Text = v.ToString();
        }

        private void FloorDec_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(FloorBox.Text, out int v)) v = 0;
            v--;
            FloorBox.Text = v.ToString();
        }

        private void CapInc_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(CapacityBox.Text, out int v)) v = 0;
            v++;
            CapacityBox.Text = v.ToString();
        }

        private void CapDec_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(CapacityBox.Text, out int v)) v = 0;
            v--;
            CapacityBox.Text = v.ToString();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(RoomNumberBox.Text)) { MessageBox.Show("Введите номер"); return; }
            if (!int.TryParse(FloorBox.Text, out int floor)) { MessageBox.Show("Введите этаж числом"); return; }

            if (room == null)
            {
                room = new Комнаты();
                db.Комнаты.Add(room);
            }

            room.RoomNumber = RoomNumberBox.Text;
            room.Floor = floor;
            room.StatusId = StatusBox.SelectedValue != null ? (int)StatusBox.SelectedValue : 1;
            if (int.TryParse(CapacityBox.Text, out int cap)) room.Capacity = cap;
            room.Description = DescriptionBox.Text;

            db.SaveChanges();
            main.LoadData();
            this.Close();
        }
    }
}
using System;
using System.Linq;
using System.Windows;

namespace Гостиница
{
    public partial class SkladWindow : Window
    {
        private ТестEntities db;
        private Склад skl;
        private Service main;
        public SkladWindow(Service mainWindow, ТестEntities context, Склад existing = null)
        {
            InitializeComponent();
            db = context;
            main = mainWindow;
            skl = existing;

            var rooms = db.Комнаты.Select(r => new { r.Id, r.RoomNumber }).ToList();
            RoomBox.ItemsSource = rooms;
            RoomBox.DisplayMemberPath = "RoomNumber";
            RoomBox.SelectedValuePath = "Id";

            var cond = db.Состояния.Select(s => new { s.Id, s.Наименование }).ToList();
            ConditionBox.ItemsSource = cond;
            ConditionBox.DisplayMemberPath = "Наименование";
            ConditionBox.SelectedValuePath = "Id";

            if (skl != null)
            {
                RoomBox.SelectedValue = skl.RoomId;
                NameBox.Text = skl.Наименование;
                DateBox.SelectedDate = skl.ReceivedDate;
                TypeBox.Text = skl.Тип;
                QuantityBox.Text = skl.Quantity.ToString();
                ConditionBox.SelectedValue = skl.ConditionId;
                PriceBox.Text = skl.Price?.ToString() ?? string.Empty;
            }

        }

        private void QtyInc_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(QuantityBox.Text, out int v)) v = 0;
            v++;
            QuantityBox.Text = v.ToString();
        }

        private void QtyDec_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(QuantityBox.Text, out int v)) v = 0;
            v--;
            QuantityBox.Text = v.ToString();
        }


        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { MessageBox.Show("Введите наименование"); return; }
            if (!int.TryParse(QuantityBox.Text, out int qty)) { MessageBox.Show("Введите количество числом"); return; }

            if (skl == null)
            {
                skl = new Склад();
                db.Склад.Add(skl);
            }

            skl.RoomId = RoomBox.SelectedValue != null ? (int)RoomBox.SelectedValue : (int?)null;
            skl.Наименование = NameBox.Text;
            skl.ReceivedDate = DateBox.SelectedDate ?? DateTime.Now;
            skl.Тип = TypeBox.Text;
            skl.Quantity = qty;
            skl.ConditionId = ConditionBox.SelectedValue != null ? (int?)ConditionBox.SelectedValue : null;
            if (decimal.TryParse(PriceBox.Text, out decimal pr)) skl.Price = pr;

            db.SaveChanges();
            main.LoadData();
            this.Close();
        }
    }
}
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
                TitleText.Text = "Редактирование позиции";
                SubtitleText.Text = "Измените количество, состояние или стоимость";
                Title = "Склад — редактирование";
                RoomBox.SelectedValue = skl.RoomId;
                NameBox.Text = skl.Наименование;
                DateBox.SelectedDate = skl.ReceivedDate;
                TypeBox.Text = skl.Тип;
                QuantityBox.Text = skl.Quantity.ToString();
                ConditionBox.SelectedValue = skl.ConditionId;
                PriceBox.Text = skl.Price?.ToString() ?? string.Empty;
            }
            else
            {
                TitleText.Text = "Новая позиция";
                SubtitleText.Text = "Имущество, расходники, количество и состояние";
                Title = "Склад — добавление";
            }
        }

        private void ShowError(string msg)
        {
            ErrorText.Text = msg;
        }

        private void QtyInc_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(QuantityBox.Text, out int v) || v < 0) v = 0;
            v++;
            QuantityBox.Text = v.ToString();
        }

        private void QtyDec_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(QuantityBox.Text, out int v) || v <= 0) v = 0;
            else v--;
            QuantityBox.Text = v.ToString();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { ShowError("Введите наименование"); return; }
            if (!int.TryParse(QuantityBox.Text, out int qty) || qty < 0) { ShowError("Введите количество целым неотрицательным числом"); return; }

            try
            {
                if (skl == null)
                {
                    skl = new Склад();
                    db.Склад.Add(skl);
                }

                skl.RoomId = RoomBox.SelectedValue != null ? (int)RoomBox.SelectedValue : (int?)null;
                skl.Наименование = NameBox.Text.Trim();
                skl.ReceivedDate = DateBox.SelectedDate ?? DateTime.Now;
                skl.Тип = TypeBox.Text.Trim();
                skl.Quantity = qty;
                skl.ConditionId = ConditionBox.SelectedValue != null ? (int?)ConditionBox.SelectedValue : null;
                if (decimal.TryParse(PriceBox.Text, out decimal pr)) skl.Price = pr;

                db.SaveChanges();
                if (main != null) main.LoadData();
                this.Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить: " + ex.Message);
            }
        }
    }
}

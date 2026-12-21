using System;
using System.Linq;
using System.Windows;

namespace Гостиница
{
    public partial class RefEditor : Window
    {
        private ТестEntities db;
        private string table;
        private object entity; // existing entity or null for add
        private Service main;

        public RefEditor(Service mainWindow, ТестEntities context, string tableName, object existing)
        {
            InitializeComponent();
            db = context;
            table = tableName;
            entity = existing;
            main = mainWindow;

            TitleText.Text = entity == null ? "Новый элемент" : "Редактирование";
            SubtitleText.Text = "Справочник «" + table + "»";
            Title = table;

            if (entity != null)
            {
                // Заполнить поля
                switch (table)
                {
                    case "ТипыОбслуживания":
                        NameBox.Text = ((ТипыОбслуживания)entity).Наименование;
                        break;
                    case "Должности":
                        NameBox.Text = ((Должности)entity).Наименование;
                        break;
                    case "СтатусыКомнат":
                        NameBox.Text = ((СтатусыКомнат)entity).Наименование;
                        break;
                    case "Состояния":
                        NameBox.Text = ((Состояния)entity).Наименование;
                        break;
                }
            }
        }

        private void ShowError(string msg)
        {
            ErrorText.Text = msg;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (string.IsNullOrWhiteSpace(NameBox.Text)) { ShowError("Введите наименование"); return; }

            try
            {
            if (entity == null)
            {
                switch (table)
                {
                    case "ТипыОбслуживания":
                        var t = new ТипыОбслуживания { Наименование = NameBox.Text };
                        db.ТипыОбслуживания.Add(t);
                        break;
                    case "Должности":
                        var d = new Должности { Наименование = NameBox.Text };
                        db.Должности.Add(d);
                        break;
                    case "СтатусыКомнат":
                        var s = new СтатусыКомнат { Наименование = NameBox.Text };
                        db.СтатусыКомнат.Add(s);
                        break;
                    case "Состояния":
                        var c = new Состояния { Наименование = NameBox.Text };
                        db.Состояния.Add(c);
                        break;
                }
            }
            else
            {
                switch (table)
                {
                    case "ТипыОбслуживания":
                        ((ТипыОбслуживания)entity).Наименование = NameBox.Text;
                        break;
                    case "Должности":
                        ((Должности)entity).Наименование = NameBox.Text;
                        break;
                    case "СтатусыКомнат":
                        ((СтатусыКомнат)entity).Наименование = NameBox.Text;
                        break;
                    case "Состояния":
                        ((Состояния)entity).Наименование = NameBox.Text;
                        break;
                }
            }

            db.SaveChanges();
            // Сохраняем, но не сбрасываем выбор справочника: обновим данные в гриде и вернёмся к той же таблице
            // Сохраним текущий выбор и затем вызовем LoadData
            try { main.CurrentRefSelection = table; } catch { }
            main.LoadData();
            try { main.RefTableBox_SelectionChanged(null, null); } catch { }
            this.Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
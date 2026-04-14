// Одиночный файл Program.cs — не использует директивы using сверху.
// Требует наличия сборки System.Data.SQLite (или подходящего провайдера SQLite) в проекте.
// Компилируется как Windows Forms приложение (.NET Framework или .NET 6+ с поддержкой WinForms).
using System.Data.SQLite;

namespace WarehouseApp
{
    public class Product
    {
        public long Id { get; set; } // 0 — новый, иначе PK в БД
        public string Name { get; set; }
        public System.DateTime ProductionDate { get; set; }
        public System.DateTime ExpiryDate { get; set; }
    }

    public class MainForm : System.Windows.Forms.Form
    {
        private System.Windows.Forms.DataGridView grid;
        private System.Windows.Forms.Button addButton;
        private System.Windows.Forms.Button deleteButton;
        private System.Windows.Forms.Button refreshButton;
        private System.ComponentModel.BindingList<Product> items;
        private string dbPath;
        private string connectionString;

        public MainForm()
        {
            this.Text = "Склад — продукты";
            this.Width = 800;
            this.Height = 500;

            grid = new System.Windows.Forms.DataGridView();
            grid.Dock = System.Windows.Forms.DockStyle.Top;
            grid.Height = 380;
            grid.AutoGenerateColumns = false;
            grid.AllowUserToAddRows = false;
            grid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;

            var colId = new System.Windows.Forms.DataGridViewTextBoxColumn();
            colId.DataPropertyName = "Id";
            colId.HeaderText = "Id";
            colId.ReadOnly = true;
            colId.Width = 60;

            var colName = new System.Windows.Forms.DataGridViewTextBoxColumn();
            colName.DataPropertyName = "Name";
            colName.HeaderText = "Название";
            colName.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;

            var colProd = new System.Windows.Forms.DataGridViewTextBoxColumn();
            colProd.DataPropertyName = "ProductionDate";
            colProd.HeaderText = "Дата производства";
            colProd.Width = 150;

            var colExp = new System.Windows.Forms.DataGridViewTextBoxColumn();
            colExp.DataPropertyName = "ExpiryDate";
            colExp.HeaderText = "Срок годности";
            colExp.Width = 150;

            grid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] { colId, colName, colProd, colExp });

            addButton = new System.Windows.Forms.Button();
            addButton.Text = "Добавить";
            addButton.Left = 10;
            addButton.Top = 390;
            addButton.Click += AddButton_Click;

            deleteButton = new System.Windows.Forms.Button();
            deleteButton.Text = "Удалить";
            deleteButton.Left = 110;
            deleteButton.Top = 390;
            deleteButton.Click += DeleteButton_Click;

            refreshButton = new System.Windows.Forms.Button();
            refreshButton.Text = "Обновить";
            refreshButton.Left = 210;
            refreshButton.Top = 390;
            refreshButton.Click += RefreshButton_Click;

            this.Controls.Add(grid);
            this.Controls.Add(addButton);
            this.Controls.Add(deleteButton);
            this.Controls.Add(refreshButton);

            grid.RowValidated += Grid_RowValidated;
            grid.UserDeletingRow += Grid_UserDeletingRow;

            // Инициализация БД
            dbPath = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "products.db");
            connectionString = "Data Source=" + dbPath + ";Version=3;";
            EnsureDatabase();
            LoadItems();

            grid.DataSource = items;
        }

        private void EnsureDatabase()
        {
            if (!System.IO.File.Exists(dbPath))
            {
                // Создать файл
                System.Data.SQLite.SQLiteConnection.CreateFile(dbPath);
            }

            using (var conn = new System.Data.SQLite.SQLiteConnection(connectionString))
            {
                conn.Open();
                string sql = @"
                CREATE TABLE IF NOT EXISTS Products (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    ProductionDate TEXT NOT NULL,
                    ExpiryDate TEXT NOT NULL
                );";
                using (var cmd = new System.Data.SQLite.SQLiteCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void LoadItems()
        {
            var list = new System.ComponentModel.BindingList<Product>();
            using (var conn = new System.Data.SQLite.SQLiteConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new System.Data.SQLite.SQLiteCommand("SELECT Id, Name, ProductionDate, ExpiryDate FROM Products ORDER BY Id", conn))
                {
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            var p = new Product();
                            p.Id = rdr.GetInt64(0);
                            p.Name = rdr.IsDBNull(1) ? "" : rdr.GetString(1);
                            var prodStr = rdr.IsDBNull(2) ? "" : rdr.GetString(2);
                            var expStr = rdr.IsDBNull(3) ? "" : rdr.GetString(3);
                            System.DateTime pd, ed;
                            if (!System.DateTime.TryParse(prodStr, out pd)) pd = System.DateTime.Today;
                            if (!System.DateTime.TryParse(expStr, out ed)) ed = System.DateTime.Today;
                            p.ProductionDate = pd;
                            p.ExpiryDate = ed;
                            list.Add(p);
                        }
                    }
                }
            }
            items = list;
            
        }

        private void AddButton_Click(object sender, System.EventArgs e)
        {
            var p = new Product() { Id = 0, Name = "Новый продукт", ProductionDate = System.DateTime.Today, ExpiryDate = System.DateTime.Today.AddDays(30) };
            items.Add(p);
            // Переместиться к новой строке для редактирования
            int row = grid.Rows.Count - 1;
            //if (row >= 0)
            //{
            //    grid.CurrentCell = grid.Rows[row].Cells[1];
            //    grid.BeginEdit(true);
            //}
        }

        private void DeleteButton_Click(object sender, System.EventArgs e)
        {
            if (grid.SelectedRows.Count == 0) return;
            var dr = grid.SelectedRows[0];
            var p = dr.DataBoundItem as Product;
            if (p == null) return;
            if (p.Id != 0)
            {
                DeleteFromDb(p.Id);
            }
            items.Remove(p);
        }

        private void RefreshButton_Click(object sender, System.EventArgs e)
        {
            LoadItems();
        }

        private void Grid_RowValidated(object sender, System.Windows.Forms.DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= grid.Rows.Count) return;
            var row = grid.Rows[e.RowIndex];
            var p = row.DataBoundItem as Product;
            if (p == null) return;

            // Валидация минимальная: имя не пустое
            if (string.IsNullOrWhiteSpace(p.Name))
            {
                System.Windows.Forms.MessageBox.Show("Название не может быть пустым.", "Ошибка", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
                return;
            }

            if (p.Id == 0)
            {
                // Insert
                InsertToDb(p);
                // перегрузить список Id из БД: проще — получить последний вставленный id
                // В SQLite last_insert_rowid доступен через connection
            }
            else
            {
                UpdateDb(p);
            }
            // Обновить привязку (для Id после вставки)
            ReloadIds();
        }

        private void Grid_UserDeletingRow(object sender, System.Windows.Forms.DataGridViewRowCancelEventArgs e)
        {
            var p = e.Row.DataBoundItem as Product;
            if (p == null) return;
            if (p.Id != 0)
            {
                DeleteFromDb(p.Id);
            }
        }

        private void InsertToDb(Product p)
        {
            using (var conn = new System.Data.SQLite.SQLiteConnection(connectionString))
            {
                conn.Open();
                using (var tran = conn.BeginTransaction())
                {
                    using (var cmd = new System.Data.SQLite.SQLiteCommand(conn))
                    {
                        cmd.CommandText = "INSERT INTO Products (Name, ProductionDate, ExpiryDate) VALUES (@n, @pd, @ed)";
                        cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@n", p.Name));
                        cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@pd", p.ProductionDate.ToString("o")));
                        cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@ed", p.ExpiryDate.ToString("o")));
                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "SELECT last_insert_rowid()";
                        long id = (long)cmd.ExecuteScalar();
                        p.Id = id;
                    }
                    tran.Commit();
                }
            }
        }

        private void UpdateDb(Product p)
        {
            using (var conn = new System.Data.SQLite.SQLiteConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new System.Data.SQLite.SQLiteCommand(conn))
                {
                    cmd.CommandText = "UPDATE Products SET Name=@n, ProductionDate=@pd, ExpiryDate=@ed WHERE Id=@id";
                    cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@n", p.Name));
                    cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@pd", p.ProductionDate.ToString("o")));
                    cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@ed", p.ExpiryDate.ToString("o")));
                    cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@id", p.Id));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void DeleteFromDb(long id)
        {
            using (var conn = new System.Data.SQLite.SQLiteConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new System.Data.SQLite.SQLiteCommand("DELETE FROM Products WHERE Id=@id", conn))
                {
                    cmd.Parameters.Add(new System.Data.SQLite.SQLiteParameter("@id", id));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void ReloadIds()
        {
            // Минимальный способ — подгрузить все Id по совпадающим полям;
            // более надёжно — просто перезагрузить весь список из БД.
            LoadItems();
        }
    }

    public static class Program
    {
        [System.STAThreadAttribute]
        public static void Main()
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new MainForm());
        }
    }
}

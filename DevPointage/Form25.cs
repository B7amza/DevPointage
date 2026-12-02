using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;   // ← مكتبة SQL Server


namespace DevPointage
{
    public partial class Form25 : DevExpress.XtraEditors.XtraForm
    {
        public Form25()
        {
            InitializeComponent();
        }

        private void btbrowser_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtdatabase.Text = dlg.SelectedPath;
                    btbackup.Enabled = true;
                }
            }
        }



// ============================================================
//  Backup SQL Server → ZIP
//  متوافق مع ConnectSqlServer.cs
// ============================================================
private void btbackup_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtdatabase.Text))
        {
            MessageBox.Show("يرجى اختيار مجلد الحفظ أولاً.", "تنبيه",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string tempBakPath = string.Empty;

        try
        {
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string bakFileName = $"backup_DEVCORE_PN_{timestamp}.bak";
            string zipFileName = $"backup_DEVCORE_PN_{timestamp}.zip";

            tempBakPath = Path.Combine(txtdatabase.Text, bakFileName);
            string finalZipPath = Path.Combine(txtdatabase.Text, zipFileName);

            // 1) نسخ احتياطي SQL Server → ملف .bak
            CreateSqlServerBackup(ConnectSqlServer.constring, tempBakPath);

            // 2) حذف ZIP قديم بنفس الاسم (احتياطاً)
            if (File.Exists(finalZipPath))
                File.Delete(finalZipPath);

            // 3) ضغط .bak إلى ZIP
            using (ZipArchive zip = ZipFile.Open(finalZipPath, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(tempBakPath, bakFileName, CompressionLevel.Optimal);
            }

            // 4) حذف .bak المؤقت
            if (File.Exists(tempBakPath))
                File.Delete(tempBakPath);

            MessageBox.Show($"تمت عملية النسخ الاحتياطي والضغط بنجاح!\nالملف: {zipFileName}",
                            "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (UnauthorizedAccessException ex)
        {
            if (!string.IsNullOrEmpty(tempBakPath) && File.Exists(tempBakPath))
                try { File.Delete(tempBakPath); } catch { }

            MessageBox.Show($"خطأ: لا توجد صلاحية للوصول إلى المجلد المحدد.\n{ex.Message}",
                            "خطأ صلاحيات", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            if (!string.IsNullOrEmpty(tempBakPath) && File.Exists(tempBakPath))
                try { File.Delete(tempBakPath); } catch { }

            MessageBox.Show($"حدث خطأ أثناء النسخ الاحتياطي والضغط: {ex.Message}",
                            "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ============================================================
    //  نسخ احتياطي SQL Server عبر BACKUP DATABASE
    // ============================================================
    private void CreateSqlServerBackup(string sourceConString, string destFilePath)
    {
        // استخراج اسم قاعدة البيانات من ConnectionString
        var builder = new SqlConnectionStringBuilder(sourceConString);
        string dbName = builder.InitialCatalog;

        if (string.IsNullOrWhiteSpace(dbName))
            throw new InvalidOperationException(
                "اسم قاعدة البيانات (Initial Catalog) غير محدد في ConnectionString.");

        // BACKUP DATABASE لا يمكن تنفيذه على قاعدة البيانات نفسها
        // → نتصل بـ master
        var masterBuilder = new SqlConnectionStringBuilder(sourceConString)
        {
            InitialCatalog = "master"
        };

        using (var conn = new SqlConnection(masterBuilder.ConnectionString))
        {
            conn.Open();

            // اقتباس آمن لاسم قاعدة البيانات
            string safeDbName;
            using (var q = new SqlCommand("SELECT QUOTENAME(@n);", conn))
            {
                q.Parameters.AddWithValue("@n", dbName);
                safeDbName = (string)q.ExecuteScalar();
            }

            string sql = $@"
            BACKUP DATABASE {safeDbName}
            TO DISK = @path
            WITH FORMAT, INIT, SKIP, NOREWIND, NOUNLOAD, STATS = 10, CHECKSUM;";

            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.CommandTimeout = 0;   // النسخ الاحتياطي قد يطول
                cmd.Parameters.AddWithValue("@path", destFilePath);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
}
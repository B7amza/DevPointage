using DevExpress.XtraEditors;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using zkemkeeper;
using System.Collections.Generic;
using System.Globalization;

namespace DevPointage
{
    public partial class Form4 : XtraForm
    {
        public Form4()
        {
            InitializeComponent();
            ConnectSqlServer.Initialized();
        }
        CZKEM zkDevice = new CZKEM(); // كائن الاتصال بالجهاز
        private void Form4_Load(object sender, EventArgs e)
        {
            try
            {
                // تهيئة إعدادات الاتصال من الريجستري
                ConnectSqlServer.Initialized();

                //XtraMessageBox.Show($"Base de données active : {ConnectSqlServer.DATABASE_NAME}");

                // الاستعلام عن جدول pointeuse
                string query = "SELECT * FROM POINTEUSE where etat='O' ORDER BY ADRESSE_IP";

                // جلب البيانات في DataTable
                DataTable dt = ConnectSqlServer.ExecuteSelect(query);

                // ربطها بالـ DataGridView أو GridControl
                tableau.DataSource = dt;

                // تنسيقات اختيارية
               // tableau.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                tableau.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

                //tableau.ReadOnly = true;                    // ✅ منع التعديل المباشر
                tableau.AllowUserToAddRows = false;         // ✅ إخفاء الصف الجديد الفارغ
                tableau.AllowUserToDeleteRows = false;      // ✅ منع الحذف المباشر
                tableau.MultiSelect = false;                // ✅ تحديد صف واحد فقط
                tableau.BackgroundColor = Color.White;      // ✅ لون الخلفية

                // ✅ تنسيق رؤوس الأعمدة
                tableau.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(0, 114, 198); // DevExpress Blue
                tableau.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
                tableau.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
                tableau.EnableHeadersVisualStyles = false;  // ✅ لتطبيق الألوان المخصصة

                // ✅ تنسيق الصفوف (Alternating Rows)
                tableau.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);

                tableau.Columns[0].Width = 50;   // ✅ ضبط عرض عمود ID (اختياري)
                tableau.Columns[0].ReadOnly = false; // ✅ السماح بالقراءة فقط لعمود ID (اختياري)
                tableau.Columns[1].Width = 150;
                tableau.Columns[2].Width = 300;
                tableau.Columns[3].Width = 100;
                tableau.Columns[1].ReadOnly = true;
                tableau.Columns[2].ReadOnly = true;
                tableau.Columns[3].ReadOnly = true;
                tableau.Columns[4].Visible = false;
                tableau.Columns[5].Visible = false;




                // ✅ تعديل عناوين الأعمدة للعرض (اختياري)
                if (tableau.Columns.Contains("LIB_POINTEUSE"))
                    tableau.Columns["LIB_POINTEUSE"].HeaderText = "Appareil";
                if (tableau.Columns.Contains("ADRESSE_IP"))
                    tableau.Columns["ADRESSE_IP"].HeaderText = "Adresse IP";
                if (tableau.Columns.Contains("N_PORT"))
                    tableau.Columns["N_PORT"].HeaderText = "Port";
                if (tableau.Columns.Contains("N_MACHINE"))
                    tableau.Columns["N_MACHINE"].HeaderText = "N_MACHINE";
                if (tableau.Columns.Contains("etat"))
                    tableau.Columns["etat"].HeaderText = "État";
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show("Erreur lors du chargement des données : " + ex.Message,
                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            bt_ajouter.Enabled = tableau.Rows.Count < Form2.nbr_machine;
        }

        private void simpleButton1_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void bt_telechargerD_Click(object sender, EventArgs e)
        {
            gridControl1.DataSource = null;
            gridView1.RefreshData();

            var lignes = LignesSelectionnees();
            if (lignes.Count == 0)
            {
                XtraMessageBox.Show("حدّد جهازاً واحداً على الأقل.", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable allData = NouvelleTableLogs();
            int dateInvalide = 0;
            int appareilsOk = 0;

            progressBar1.Minimum = 0;
            progressBar1.Maximum = lignes.Count;
            progressBar1.Value = 0;
            progressBar1.Visible = true;

            foreach (DataGridViewRow row in lignes)
            {
                string ip = row.Cells[1].Value?.ToString().Trim();
                string portStr = row.Cells[3].Value?.ToString().Trim();

                if (string.IsNullOrEmpty(ip) || !int.TryParse(portStr, out int port))
                {
                    XtraMessageBox.Show("⚠️ بيانات الاتصال غير صحيحة لأحد الأجهزة (IP أو المنفذ).", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    continue;
                }

                try
                {
                    if (!zkDevice.Connect_Net(ip, port))
                    {
                        int err = 0;
                        zkDevice.GetLastError(ref err);
                        XtraMessageBox.Show($"❌ فشل الاتصال بالجهاز {ip}:{port} | كود الخطأ: {err}", "Erreur",
                                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        continue;
                    }

                    zkDevice.EnableDevice(1, false);        // تعطيل الجهاز مؤقتاً أثناء القراءة
                    LireLogs(allData, ref dateInvalide);

                    row.Cells[0].ReadOnly = true;
                    row.DefaultCellStyle.BackColor = Color.Lime;
                    appareilsOk++;
                }
                catch (Exception ex)
                {
                    XtraMessageBox.Show($"خطأ في الجهاز {ip}: {ex.Message}", "Erreur",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    // دائماً: نعيد تفعيل الجهاز ونقطع الاتصال، حتى عند الاستثناء أو continue
                    try { zkDevice.EnableDevice(1, true); } catch { }
                    try { zkDevice.Disconnect(); } catch { }

                    if (progressBar1.Value < progressBar1.Maximum) progressBar1.Value++;
                    Application.DoEvents();
                }
            }

            AfficherLogs(allData);

            if (allData.Rows.Count == 0)
            {
                progressBar1.Visible = false;
                XtraMessageBox.Show(appareilsOk == 0
                                        ? "⚠️ لم يتم تحميل بيانات من أي جهاز."
                                        : "⚠️ لا توجد بيانات في الأجهزة المحددة.",
                                    "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (!SauvegarderPointages(allData, out int nouveaux, out int doublons, out int invalides, out string erreur))
            {
                XtraMessageBox.Show($"توقف الحفظ بسبب خطأ في قاعدة البيانات:\n{erreur}\n\nتم حفظ {nouveaux} سجل قبل التوقف.",
                                    "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            XtraMessageBox.Show(
                $"✅ العملية مكتملة!\n✔ سجلات جديدة: {nouveaux}\n✖ سجلات مكررة: {doublons}" +
                (invalides + dateInvalide > 0 ? $"\n⚠️ سجلات غير صالحة (لم تُحفظ): {invalides + dateInvalide}" : ""),
                "إتمام العملية", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void bt_telechargerAttlog_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "DAT Files (*.dat)|*.dat|Text Files (*.txt)|*.txt|All Files (*.*)|*.*";
                openFileDialog.Title = "Sélectionner le fichier des pointages (attlog)";

                if (openFileDialog.ShowDialog() != DialogResult.OK) return;

                string filePath = openFileDialog.FileName;
                DataTable dt = NouvelleTableLogs();
                int lignesInvalides = 0;

                string[] formats =
                {
            "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd H:mm:ss", "yyyy-MM-dd HH:mm",
            "yyyy/MM/dd HH:mm:ss"
        };

                try
                {
                    var lignes = File.ReadAllLines(filePath);

                    progressBar1.Minimum = 0;
                    progressBar1.Maximum = Math.Max(lignes.Length, 1);
                    progressBar1.Value = 0;
                    progressBar1.Visible = true;

                    foreach (string ligne in lignes)
                    {
                        if (progressBar1.Value < progressBar1.Maximum) progressBar1.Value++;
                        if (string.IsNullOrWhiteSpace(ligne)) continue;

                        string[] parties = ligne.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parties.Length < 2) { lignesInvalides++; continue; }

                        string matricule = parties[0].Trim();
                        string fullDateTimeStr = parties[1].Trim();
                        if (parties.Length >= 3) fullDateTimeStr += " " + parties[2].Trim();

                        if (DateTime.TryParseExact(fullDateTimeStr, formats, CultureInfo.InvariantCulture,
                                                   DateTimeStyles.None, out DateTime dateHeure))
                        {
                            dt.Rows.Add(matricule, dateHeure.Date,
                                        dateHeure.ToString("HH:mm", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            lignesInvalides++;
                        }

                        Application.DoEvents();
                    }

                    AfficherLogs(dt);

                    if (dt.Rows.Count == 0)
                    {
                        progressBar1.Visible = false;
                        XtraMessageBox.Show("لا توجد أسطر صالحة في الملف.", "Information",
                                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    if (!SauvegarderPointages(dt, out int nouveaux, out int doublons, out int invalides, out string erreur))
                    {
                        XtraMessageBox.Show($"توقف الحفظ بسبب خطأ في قاعدة البيانات:\n{erreur}\n\nتم حفظ {nouveaux} سجل قبل التوقف.",
                                            "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    int nonSauves = invalides + lignesInvalides;
                    XtraMessageBox.Show(
                        $"✅ تم تحميل الملف: {Path.GetFileName(filePath)}\n✔ جديد: {nouveaux} | ✖ مكرر: {doublons}" +
                        (nonSauves > 0 ? $"\n⚠️ أسطر غير صالحة (لم تُحفظ): {nonSauves}" : ""),
                        "نجاح العملية", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    progressBar1.Visible = false;
                    XtraMessageBox.Show($"خطأ أثناء المعالجة: {ex.Message}", "Erreur",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void bt_ajouter_Click(object sender, EventArgs e)
        {
            Form18 fn_ajouterpointeuse = new Form18();
            Form18.insertion_modification = 0; // وضع الإدراج
            fn_ajouterpointeuse.ShowDialog();
            fn_ajouterpointeuse.Dispose();
            Form4_Load(sender,e);
        }

        private void bt_supprimer_Click(object sender, EventArgs e)
        {
            if (tableau.CurrentRow == null)
            {
                XtraMessageBox.Show("حدّد جهازاً من القائمة.", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            supprimerPointeuse(tableau.CurrentRow.Cells["ADRESSE_IP"].Value.ToString());   // تعيد التحميل بنفسها عند النجاح
        }

        private void btnSupprimerLogs_Click(object sender, EventArgs e)
        {
            var lignes = LignesSelectionnees();
            if (lignes.Count == 0)
            {
                XtraMessageBox.Show("حدّد جهازاً واحداً على الأقل.", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var result = XtraMessageBox.Show(
                "سيتم أولاً تحميل سجلات كل جهاز محدد وحفظها في قاعدة البيانات، ثم مسحها من الجهاز.\n" +
                "المسح من الجهاز غير قابل للتراجع.\n\nهل تريد المتابعة؟",
                "تأكيد المسح", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;

            foreach (DataGridViewRow row in lignes)
            {
                string ip = row.Cells[1].Value?.ToString().Trim();
                string portStr = row.Cells[3].Value?.ToString().Trim();

                if (string.IsNullOrEmpty(ip) || !int.TryParse(portStr, out int port))
                {
                    XtraMessageBox.Show("⚠️ بيانات الاتصال غير صحيحة لأحد الأجهزة (IP أو المنفذ).", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    continue;
                }

                try
                {
                    if (!zkDevice.Connect_Net(ip, port))
                    {
                        int err = 0;
                        zkDevice.GetLastError(ref err);
                        XtraMessageBox.Show($"❌ فشل الاتصال بالجهاز {ip}:{port} | كود الخطأ: {err}", "Erreur",
                                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        continue;
                    }

                    zkDevice.EnableDevice(1, false);   // يمنع وصول بصمات جديدة أثناء العملية

                    // 1) قراءة السجلات
                    DataTable logs = NouvelleTableLogs();
                    int dateInvalide = 0;
                    LireLogs(logs, ref dateInvalide);

                    // 2) الحفظ في القاعدة
                    int invalides = 0;
                    if (logs.Rows.Count > 0)
                    {
                        if (!SauvegarderPointages(logs, out int nouveaux, out int doublons, out invalides, out string erreur))
                        {
                            XtraMessageBox.Show($"{ip} : فشل الحفظ في القاعدة، لم يُمسح شيء من الجهاز.\n{erreur}",
                                                "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            continue;
                        }
                    }

                    // 3) لا نمسح إن وُجد سجل لم يُحفظ (تاريخ تالف أو رقم مستخدم أطول من 5 خانات)
                    if (dateInvalide > 0 || invalides > 0)
                    {
                        XtraMessageBox.Show(
                            $"{ip} : يوجد {dateInvalide + invalides} سجل غير صالح لم يُحفظ، لذلك لم يُمسح شيء من الجهاز.",
                            "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        continue;
                    }

                    // 4) المسح
                    if (zkDevice.ClearGLog(1))
                    {
                        zkDevice.RefreshData(1);
                        row.DefaultCellStyle.BackColor = Color.Lime;
                        XtraMessageBox.Show($"✅ {ip} : تم حفظ {logs.Rows.Count} سجل ثم مسحها من الجهاز.",
                                            "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        XtraMessageBox.Show($"⚠️ {ip} : تم حفظ السجلات لكن فشل مسحها من الجهاز.",
                                            "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                catch (Exception ex)
                {
                    XtraMessageBox.Show($"خطأ في الجهاز {ip}: {ex.Message}", "Erreur",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    try { zkDevice.EnableDevice(1, true); } catch { }
                    try { zkDevice.Disconnect(); } catch { }
                }
            }
        }

        private void tableau_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            Form18 fn_ajouterpointeuse = new Form18();
            Form18.insertion_modification = 1; // وضع التعديل
            fn_ajouterpointeuse.txt_ip.Text = tableau.Rows[e.RowIndex].Cells["ADRESSE_IP"].Value.ToString();
            fn_ajouterpointeuse.txt_lib.Text = tableau.Rows[e.RowIndex].Cells["LIB_POINTEUSE"].Value.ToString();
            fn_ajouterpointeuse.txt_ip.Enabled = false; // منع تعديل IP أثناء التعديل
            fn_ajouterpointeuse.txt_lib.Enabled = true; // السماح بتعديل الاسم
            fn_ajouterpointeuse.ShowDialog();
            fn_ajouterpointeuse.Dispose();
            Form4_Load(null, null); // إعادة تحميل البيانات بعد الإضافة
        }

        private void supprimerPointeuse(string ip)
        {
            // ✅ تأكيد الحذف
            var result = XtraMessageBox.Show($"هل أنت متأكد أنك تريد حذف الجهاز {ip}؟",
                                              "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;
            string query = "DELETE FROM POINTEUSE WHERE ADRESSE_IP = @ip";
            var param = new SqlParameter("@ip", ip);
            int rowsAffected = ConnectSqlServer.ExecuteNonQuery(query, param);
            if (rowsAffected > 0)
            {
                XtraMessageBox.Show("✅ تم حذف الجهاز بنجاح.", "Succès", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Form4_Load(null, null); // إعادة تحميل البيانات بعد الحذف
            }
            else
            {
                XtraMessageBox.Show("❌ فشل في حذف الجهاز. قد يكون غير موجود.", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void bt_telechargerD_MouseHover(object sender, EventArgs e)
        {
            // عرض تلميح عند المرور على زر تحميل البيانات
            ToolTip toolTip = new ToolTip();
            toolTip.SetToolTip(bt_telechargerD, "تحميل بيانات الحضور من الأجهزة المحددة في القائمة.");
        }

        private void bt_ajouter_MouseHover(object sender, EventArgs e)
        {
            // عرض تلميح عند المرور على زر إضافة جهاز
            ToolTip toolTip = new ToolTip();
            toolTip.SetToolTip(bt_ajouter, "إضافة جهاز جديد إلى القائمة.");
        }

        private void bt_supprimer_MouseHover(object sender, EventArgs e)
        {
            // عرض تلميح عند المرور على زر حذف جهاز
            ToolTip toolTip = new ToolTip();
            toolTip.SetToolTip(bt_supprimer, "حذف الجهاز المحدد من القائمة.");
        }

        private void btnSupprimerLogs_MouseHover(object sender, EventArgs e)
        {
            // عرض تلميح عند المرور على زر حذف سجلات الحضور
            ToolTip toolTip = new ToolTip();
            toolTip.SetToolTip(btnSupprimerLogs, "احذر! هذا سيؤدي إلى حذف جميع سجلات الحضور من الجهاز المحدد.");
        }

        private void bt_telechargerAttlog_MouseHover(object sender, EventArgs e)
        {
            // عرض تلميح عند المرور على زر تحميل ملف attlog
            ToolTip toolTip = new ToolTip();
            toolTip.SetToolTip(bt_telechargerAttlog, "تحميل بيانات الحضور من ملف attlog الذي يحتوي على سجلات الحضور.");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { zkDevice?.Disconnect(); } catch { }
            base.OnFormClosing(e);
        }
        // جدول التمريرات: التاريخ من نوع DateTime حقيقي (لا نص بصيغة اللغة ثم قراءته من جديد)
        private DataTable NouvelleTableLogs()
        {
            DataTable dt = new DataTable();
            dt.Columns.Add("Matricule", typeof(string));
            dt.Columns.Add("Date_Pointage", typeof(DateTime));
            dt.Columns.Add("Heure_Pointage", typeof(string));
            return dt;
        }

        // الأجهزة التي حدّدها المستخدم بالـ CheckBox (القيمة "O")
        private List<DataGridViewRow> LignesSelectionnees()
        {
            var res = new List<DataGridViewRow>();
            foreach (DataGridViewRow row in tableau.Rows)
            {
                if (row.IsNewRow) continue;
                if (row.Cells[0].Value?.ToString().Trim().ToUpper() == "O") res.Add(row);
            }
            return res;
        }

        // يقرأ كل سجلات الجهاز المتصل حالياً (الاتصال وتعطيل الجهاز مسؤولية المستدعي)
        private void LireLogs(DataTable cible, ref int dateInvalide)
        {
            zkDevice.ReadGeneralLogData(1);

            string sEnrollNumber;
            int idwVerifyMode, idwInOutMode, idwYear, idwMonth, idwDay, idwHour, idwMinute, idwSecond;
            int idwWorkcode = 0;

            while (zkDevice.SSR_GetGeneralLogData(1, out sEnrollNumber, out idwVerifyMode, out idwInOutMode,
                                                  out idwYear, out idwMonth, out idwDay,
                                                  out idwHour, out idwMinute, out idwSecond,
                                                  ref idwWorkcode))
            {
                DateTime dateTime;
                try { dateTime = new DateTime(idwYear, idwMonth, idwDay, idwHour, idwMinute, idwSecond); }
                catch (ArgumentOutOfRangeException) { dateInvalide++; continue; }   // سجل بتاريخ تالف

                // الساعة بصيغة HH:mm (5 خانات) لأن العمود HEURS_POINTAGE من نوع varchar(5)
                cible.Rows.Add(sEnrollNumber.Trim(), dateTime.Date,
                               dateTime.ToString("HH:mm", CultureInfo.InvariantCulture));
            }
        }

        // يعرض التمريرات في الشبكة بتاريخ مقروء
        private void AfficherLogs(DataTable dt)
        {
            gridControl1.DataSource = dt;

            var c = gridView1.Columns["Date_Pointage"];
            if (c != null)
            {
                c.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
                c.DisplayFormat.FormatString = "dd/MM/yyyy";
            }
            gridView1.BestFitColumns();
        }

        // تحفظ التمريرات: تعدّ الجديد والمكرر وغير الصالح، وتتوقف عند أول خطأ في القاعدة
        private bool SauvegarderPointages(DataTable dt, out int nouveaux, out int doublons,
                                          out int invalides, out string erreur)
        {
            nouveaux = 0; doublons = 0; invalides = 0; erreur = null;

            string query = @"
        IF NOT EXISTS (SELECT 1 FROM CHARGEMENT_POITEUSE
                       WHERE MATRI = @matri AND DATE_POINTAGE = @dateP AND HEURS_POINTAGE = @hourP)
        BEGIN
            INSERT INTO CHARGEMENT_POITEUSE (MATRI, DATE_POINTAGE, HEURS_POINTAGE, DATE_TELECHARGEMENT)
            VALUES (@matri, @dateP, @hourP, GETDATE())
        END";

            progressBar1.Minimum = 0;
            progressBar1.Maximum = Math.Max(dt.Rows.Count, 1);
            progressBar1.Value = 0;
            progressBar1.Visible = true;

            try
            {
                foreach (DataRow row in dt.Rows)
                {
                    string matricule = row["Matricule"]?.ToString().Trim();
                    string heure = row["Heure_Pointage"]?.ToString().Trim();

                    // MATRI من نوع char(5): رقم أطول لا يمكن حفظه
                    if (string.IsNullOrEmpty(matricule) || matricule.Length > 5
                        || row["Date_Pointage"] == DBNull.Value || string.IsNullOrEmpty(heure))
                    {
                        invalides++;
                    }
                    else
                    {
                        SqlParameter[] parameters = {
                    // نفس نوع العمود تماماً، فلا يُحوَّل العمود إلى nvarchar عند كل مقارنة
                    new SqlParameter("@matri", SqlDbType.Char, 5) { Value = matricule },
                    new SqlParameter("@dateP", SqlDbType.Date) { Value = Convert.ToDateTime(row["Date_Pointage"]).Date },
                    new SqlParameter("@hourP", SqlDbType.VarChar, 5) { Value = heure }
                };

                        if (!ConnectSqlServer.TryExecuteNonQuery(query, parameters, out int rows, out string err))
                        {
                            erreur = err;
                            return false;      // نتوقف: لا آلاف الرسائل
                        }

                        if (rows > 0) nouveaux++; else doublons++;
                    }

                    if (progressBar1.Value < progressBar1.Maximum) progressBar1.Value++;
                    Application.DoEvents();
                }
                return true;
            }
            finally
            {
                progressBar1.Visible = false;
            }
        }
    }
}

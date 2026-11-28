using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DevPointage
{
    public partial class Form17 : DevExpress.XtraEditors.XtraForm
    {
        public Form17()
        {
            InitializeComponent();
            ConnectSqlServer.Initialized();
        }
        public TimeSpan hr_entree, hr_sortie;
        private void Form17_Load(object sender, EventArgs e)
        {
            LoadHoraire_travail();
            load_affectation_data();
            cb_structure.SelectedIndex = -1;

            ConfigureDataGridView(tableau);
            ConfigureDataGridView(entet2);

            AfficherDernierTelechargement();
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void labelControl2_Click(object sender, EventArgs e)
        {

        }

        private void groupControl1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void ch_tous_CheckedChanged(object sender, EventArgs e)
        {
            if (ch_tous.Checked)
            {
                cb_structure.Enabled = false;
                txt_matricule.Enabled = false;
                lb_nom_prenom.Visible = false;

                cb_structure.SelectedIndex = -1;
                txt_matricule.Text = "";

                ch_structure.Enabled = false;
                ch_matricule.Enabled = false;

                ch_structure.Checked = false;
                ch_matricule.Checked = false;

            }
             else
            {
                cb_structure.Enabled = true;
                txt_matricule.Enabled = true;
                lb_nom_prenom.Visible = true;

                cb_structure.SelectedIndex = -1;
                txt_matricule.Text = "";

                ch_structure.Enabled = true;
                ch_matricule.Enabled = true;

                ch_structure.Checked = false;
                ch_matricule.Checked = false;
            }
        }

        private void load_personnel_details()
        {
            string matricule = txt_matricule.Text.Trim();
            if (string.IsNullOrEmpty(matricule))
            {
                lb_nom_prenom.Text = "";
                lb_nom_prenom.Visible = false;
                return;
            }
            string query = "SELECT nom, prenom , fonction.lib_fonction , affectation.lib_affect  FROM Personnel,fonction,affectation WHERE personnel.id_fonction=fonction.c_fonct and personnel.id_affectation=affectation.c_affect and matricule = @matricule";
            SqlParameter[] parameters = {
              new SqlParameter("@matricule", matricule)
                                        };
            DataTable dt = ConnectSqlServer.ExecuteSelect(query, parameters);
            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[0];
                lb_nom_prenom.Text = row["nom"].ToString() + " " + row["prenom"].ToString();
                lb_nom_prenom.Visible = true;

            }
            else
            {
                lb_nom_prenom.Text = "";
                lb_nom_prenom.Visible = false;
                XtraMessageBox.Show("المستخدم غير موجود", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            }
        }

        private void txt_matricule_Leave(object sender, EventArgs e)
        {
            load_personnel_details();
            //vider le datagridview 
            tableau.DataSource = null;
            tableau.Rows.Clear();
            tableau.Refresh();
            //vider le datagridview 
            entet2.RowCount = 0;

        }

        private void txt_matricule_KeyDown(object sender, KeyEventArgs e)
        {
            // 1. التحقق من ضغط زر Enter
            if (e.KeyCode == Keys.Enter)
            {

                e.SuppressKeyPress = true;   // بدون صوت التنبيه
                bt_apercu.Focus();           // Leave مرة واحدة فقط

            }
        }

        private void load_affectation_data()
        {

            string query = "SELECT c_affect, lib_affect FROM Affectation ORDER BY lib_affect";



            DataTable dt = ConnectSqlServer.ExecuteSelect(query);
            

                        cb_structure.DisplayMember = "lib_affect"; // ما يظهر للمستخدم
                        cb_structure.ValueMember = "c_affect";     // القيمة الداخلية
                        cb_structure.DataSource = dt;


            

        }

        private void cb_structure_SelectedIndexChanged(object sender, EventArgs e)
        {
           // lb_direction.Text = cb_structure.Text;
        }

        private void ch_structure_CheckedChanged(object sender, EventArgs e)
        {
            if (ch_structure.Checked)
            {
                cb_structure.Enabled = true;
                txt_matricule.Enabled = false;
                lb_nom_prenom.Visible = false;
                cb_structure.SelectedIndex = -1;
                txt_matricule.Text = "";

                ch_tous.Checked = false;
                ch_tous.Enabled = false;

                ch_matricule.Checked = false;
                ch_matricule.Enabled = false;

            }
            else
            {
                cb_structure.Enabled = false;
                txt_matricule.Enabled = true;
                lb_nom_prenom.Visible = true;
                cb_structure.SelectedIndex = -1;
                txt_matricule.Text = "";

                ch_tous.Checked = false;
                ch_tous.Enabled = true;

                ch_matricule.Checked = false;
                ch_matricule.Enabled = true;
            }
        }

        private void ch_matricule_CheckedChanged(object sender, EventArgs e)
        {
            if (ch_matricule.Checked)
            {
                cb_structure.Enabled = false;
                txt_matricule.Enabled = true;
                lb_nom_prenom.Visible = true;
                cb_structure.SelectedIndex = -1;
                txt_matricule.Text = "";

                ch_tous.Checked = false;
                ch_tous.Enabled = false;

                ch_structure.Checked = false;
                ch_structure.Enabled = false;

            }
            else
            {
                cb_structure.Enabled = true;
                txt_matricule.Enabled = false;
                lb_nom_prenom.Visible = false;
                cb_structure.SelectedIndex = -1;
                txt_matricule.Text = "";

                ch_tous.Checked = false;
                ch_tous.Enabled = true;

                ch_structure.Checked = false;
                ch_structure.Enabled = true;
            }
        }
        private void ConfigureDataGridView(DataGridView dgv)
        {
            foreach (DataGridViewColumn col in dgv.Columns)
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
        }

        private void bt_apercu_Click(object sender, EventArgs e)
        {
            tableau.DataSource = null;
            entet2.Rows.Clear();            // لا تبقى صفوف قديمة عند أي توقف مبكر

            // جدول العمل مختار؟ (بدونه تُتجاهل كل التمريرات)
            if (cb_horaire_travail.SelectedValue == null)
            {
                XtraMessageBox.Show("الرجاء اختيار جدول العمل", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            chargement_horaire_travail();   // يضمن أن الساعات تخص التاريخ الحالي

            // نوع القائمة مختار؟
            if (!ch_structure.Checked && !ch_matricule.Checked && !ch_tous.Checked)
            {
                XtraMessageBox.Show("الرجاء اختيار: الكل أو هيكل أو مستخدم", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable dtPersonnel = null;

            if (ch_structure.Checked)
            {
                if (cb_structure.SelectedIndex == -1)
                {
                    XtraMessageBox.Show("الرجاء اختيار الهيكل", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string c_affect = cb_structure.SelectedValue?.ToString() ?? "";
                string query = @"SELECT matricule, CONCAT(ISNULL(nom,''), ' ', ISNULL(prenom,'')) AS nom
                         FROM Personnel
                         WHERE id_affectation = @c_affect
                           AND LOWER(LTRIM(RTRIM(ISNULL(type_agent, '')))) <> 'bloque'
                         ORDER BY nom";
                SqlParameter[] parameters = { new SqlParameter("@c_affect", c_affect) };
                dtPersonnel = ConnectSqlServer.ExecuteSelect(query, parameters);
            }
            else if (ch_matricule.Checked)
            {
                if (string.IsNullOrEmpty(txt_matricule.Text.Trim()))
                {
                    XtraMessageBox.Show("الرجاء إدخال رقم المستخدم", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string query = @"SELECT matricule, CONCAT(ISNULL(nom,''), ' ', ISNULL(prenom,'')) AS nom
                         FROM Personnel WHERE matricule = @matricule";
                SqlParameter[] parameters = { new SqlParameter("@matricule", txt_matricule.Text.Trim()) };
                dtPersonnel = ConnectSqlServer.ExecuteSelect(query, parameters);
            }
            else if (ch_tous.Checked)
            {
                string query = @"SELECT matricule, CONCAT(ISNULL(nom,''), ' ', ISNULL(prenom,'')) AS nom
                         FROM Personnel
                         WHERE LOWER(LTRIM(RTRIM(ISNULL(type_agent, '')))) <> 'bloque'
                         ORDER BY nom";
                dtPersonnel = ConnectSqlServer.ExecuteSelect(query);
            }

            if (dtPersonnel == null || dtPersonnel.Rows.Count == 0)
            {
                XtraMessageBox.Show("لا يوجد موظفون مطابقون", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            tableau.DataSource = dtPersonnel;
            if (tableau.Columns.Contains("nom"))
            {
                tableau.Columns["nom"].Width = 250;
                tableau.Columns["nom"].HeaderText = "الاسم واللقب";
            }
            ConfigureDataGridView(tableau);

            entet2.RowCount = 0;
            DateTime jour = date_jour.Value.Date;

            // كل تمريرات اليوم وكل غياباته دفعة واحدة (استعلامان لكل القائمة)
            Dictionary<string, List<TimeSpan>> pointages = ChargerPointagesDuJour(jour);
            Dictionary<string, string> absences = ChargerAbsencesDuJour(jour);

            // عطلة رسمية في هذا اليوم؟ (null إن لم يكن)
            string libFerie = ChargerFerieDuJour(jour);

            // آخر تحميل: لا نعلّم "Absent" إلا على الأيام التي سبقته
            DateTime dernierTelechargement = ChargerDateDernierTelechargement();

            // الموظفون غير الملزمين بالتمرير: لا "Absent" عليهم
            HashSet<string> nonSoumis = ChargerNonSoumis();

            // يوم عمل = له ساعات في الجدول المختار وليس جمعة أو سبتاً
            bool jourTravaille = hr_entree > TimeSpan.Zero && hr_sortie > TimeSpan.Zero
                                 && jour.DayOfWeek != DayOfWeek.Friday
                                 && jour.DayOfWeek != DayOfWeek.Saturday;

            bool peutMarquerAbsent = jourTravaille && libFerie == null
                                     && jour < DateTime.Today && jour < dernierTelechargement;

            foreach (DataGridViewRow row in tableau.Rows)
            {
                if (row.IsNewRow) continue;

                // نضيف سطر entet2 دائماً ليبقى متطابقاً مع سطر tableau
                int entetIndex = entet2.Rows.Add();
                DataGridViewRow entetRow = entet2.Rows[entetIndex];

                // أوقات الجدول المطبَّق: تظهر في الشبكة وفي التقرير المطبوع
                if (hr_entree > TimeSpan.Zero) entetRow.Cells[1].Value = hr_entree.ToString(@"hh\:mm");
                if (hr_sortie > TimeSpan.Zero) entetRow.Cells[5].Value = hr_sortie.ToString(@"hh\:mm");

                string matricule = row.Cells[0].Value?.ToString()?.Trim();
                if (string.IsNullOrEmpty(matricule)) continue;

                int position = 3;            // الخانتان 3 و 4 فقط للتمريرات الوسطية
                bool entreeFaite = false;

                // معالجة التمريرات (مرتّبة حسب الساعة)
                List<TimeSpan> liste;
                if (pointages.TryGetValue(matricule, out liste))
                {
                    foreach (TimeSpan hr_pointage in liste)
                    {
                        if (hr_pointage <= hr_entree)
                        {
                            // دخول في الوقت أو قبله: نحتفظ بأول تمريرة فقط
                            if (!entreeFaite)
                            {
                                entetRow.Cells[0].Value = hr_pointage.ToString(@"hh\:mm");
                                entreeFaite = true;
                            }
                        }
                        else if (hr_sortie > TimeSpan.Zero && hr_pointage >= hr_sortie)
                        {
                            // خروج: آخر تمريرة هي التي تبقى
                            entetRow.Cells[6].Value = hr_pointage.ToString(@"hh\:mm");

                            double extra = (hr_pointage - hr_sortie).TotalMinutes;
                            entetRow.Cells[7].Value = extra >= Form2.plage_hrs
                                ? TimeSpan.FromMinutes(extra).ToString(@"hh\:mm")
                                : null;
                        }
                        else if (hr_entree > TimeSpan.Zero)
                        {
                            // بين الدخول والخروج
                            double retard = (hr_pointage - hr_entree).TotalMinutes;

                            if (!entreeFaite && retard <= Form2.plage_retards)
                            {
                                entetRow.Cells[0].Value = hr_pointage.ToString(@"hh\:mm");
                                entetRow.Cells[2].Value = retard.ToString("0");
                                entreeFaite = true;
                            }
                            else if (position <= 4)
                            {
                                entetRow.Cells[position].Value = hr_pointage.ToString(@"hh\:mm");
                                position++;
                            }
                        }
                    }
                }

                // الغيابات والعطل
                string obs;
                bool aAbsence = absences.TryGetValue(matricule, out obs);

                if (libFerie != null)
                {
                    // عطلة رسمية: كل الصفوف خضراء، وتُضاف إليها الإجازة إن وُجدت
                    row.DefaultCellStyle.BackColor = Color.FromArgb(200, 230, 200);
                    entetRow.DefaultCellStyle.BackColor = Color.FromArgb(200, 230, 200);

                    string texteFerie = "Férié : " + libFerie;
                    entetRow.Cells[8].Value = aAbsence ? texteFerie + " | " + obs : texteFerie;
                }
                else if (aAbsence)
                {
                    entetRow.Cells[8].Value = obs;
                }
                else if (peutMarquerAbsent && !pointages.ContainsKey(matricule) && !nonSoumis.Contains(matricule))
                {
                    // يوم عمل مضى، بلا تمريرة وبلا غياب مبرَّر
                    entetRow.Cells[8].Value = "Absent";
                    entetRow.Cells[8].Style.ForeColor = Color.Red;
                }
            }
            // نحفظ معطيات هذه المعاينة: الطباعة تعتمد عليها لا على الحقول الحالية
            dateApercu = jour;
            structureApercu = ch_structure.Checked ? cb_structure.Text : "";

            AfficherDernierTelechargement();
        }
         
       
        private void LoadHoraire_travail()
        {
            string query = "SELECT code,designation FROM HORAIRE_TRAVAIL ";
            
            DataTable dt = ConnectSqlServer.ExecuteSelect(query);
            cb_horaire_travail.DisplayMember = "designation"; // ما يظهر للمستخدم
            cb_horaire_travail.ValueMember = "code";     // القيمة الداخلية
            cb_horaire_travail.DataSource = dt;
        }

        private void cb_horaire_travail_SelectedIndexChanged(object sender, EventArgs e)
        {
            chargement_horaire_travail();
        }

        private void entet2_Scroll(object sender, ScrollEventArgs e)
        {
            int idx = entet2.FirstDisplayedScrollingRowIndex;
            if (idx >= 0 && idx < tableau.Rows.Count && tableau.FirstDisplayedScrollingRowIndex != idx)
                tableau.FirstDisplayedScrollingRowIndex = idx;
        }

        private void entet2_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && tableau.Rows.Count > e.RowIndex)
                tableau.Rows[e.RowIndex].Selected = true;
        }

        private void tableau_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && entet2.Rows.Count > e.RowIndex)
            {
                entet2.CurrentCell = entet2.Rows[e.RowIndex].Cells[0];
                entet2.Rows[e.RowIndex].Selected = true;
            }
        }

        private void tableau_Scroll(object sender, ScrollEventArgs e)
        {
            int idx = tableau.FirstDisplayedScrollingRowIndex;
            if (idx >= 0 && idx < entet2.Rows.Count && entet2.FirstDisplayedScrollingRowIndex != idx)
                entet2.FirstDisplayedScrollingRowIndex = idx;
        }

        public DataSet ds;
        private DateTime dateApercu;
        private string structureApercu = "";

        //public Reports.XtraReport_PointageJR XtraReport_PointageJR1 = new Reports.XtraReport_PointageJR();
        private void bt_imprimer_Click(object sender, EventArgs e)
        {
            if (entet2.Rows.Count == 0)
            {
                XtraMessageBox.Show("الرجاء إجراء معاينة أولاً", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            //Form2.fn_imprission = new Form_imprission();
            ds = new DataSet1();
            ds.Tables["dts_pointage"].Clear();

            // يفضل التأكد من وجود أسطر قبل البدء
            for (int i = 0; i < entet2.Rows.Count; i++)
            {
                // دالة مساعدة لتجنب التكرار والتعامل مع القيم الفارغة
                ds.Tables["dts_pointage"].Rows.Add(
                    GetCellValue(entet2, i, 0),
                    GetCellValue(entet2, i, 1),
                    GetCellValue(entet2, i, 2),
                    GetCellValue(entet2, i, 3),
                    GetCellValue(entet2, i, 4),
                    GetCellValue(entet2, i, 5),
                    GetCellValue(entet2, i, 6),
                    GetCellValue(entet2, i, 7),
                    GetCellValue(entet2, i, 8),
                    cb_structure.Text,
                    GetCellValue(tableau, i, 0),
                    GetCellValue(tableau, i, 1),
                    dateApercu.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture),
                    dateApercu.ToString("MMMM", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"))
                );
            }

            // ✅ تقرير جديد في كل مرة
            var report = new Reports.XtraReport_PointageJR();
            report.DataSource = ds;
            report.RequestParameters = false;
            report.DernierTelechargement = lb_max_date_telechargement.Text;
            // ✅ نافذة طباعة جديدة أيضاً
            using (var frm = new Form_imprission())
            {
                Form2.fn_imprission = frm;
                frm.documentViewer1.DocumentSource = report;
                report.CreateDocument();           // يفرض إعادة بناء المستند بالبيانات الحالية
                frm.ShowDialog();
            }
        }

        // دالة مساعدة لجعل الكود أنظف
        private string GetCellValue(DataGridView dgv, int rowIndex, int colIndex)
        {
            var value = dgv.Rows[rowIndex].Cells[colIndex].Value;
            // إذا كانت القيمة فارغة، نرجع نقطة أو نص فارغ حسب رغبتك
            return value != null ? value.ToString() : ".";
        }

        private void date_jour_ValueChanged(object sender, EventArgs e)
        {
            chargement_horaire_travail();
            
        }

        private void chargement_horaire_travail()
        {
            hr_entree = TimeSpan.Zero;
            hr_sortie = TimeSpan.Zero;

            // عناوين افتراضية (تُستبدل بالأوقات الفعلية إن وُجدت)
            if (entet2.Columns.Count > 5)
            {
                entet2.Columns[1].HeaderText = "Entrée prév.";
                entet2.Columns[5].HeaderText = "Sortie prév.";
            }

            if (cb_horaire_travail.SelectedValue == null) return;

            string horaire_trv = cb_horaire_travail.SelectedValue.ToString();
            string s_horaire = "";

            string query = "SELECT Code, Designation, SAM, DIM, LUN, MAR, MER, JEU, VEN FROM HORAIRE_TRAVAIL WHERE code = @code";
            SqlParameter[] parameters = {
        new SqlParameter("@code", SqlDbType.Char, 5) { Value = horaire_trv }
    };
            DataTable dt_horaire = ConnectSqlServer.ExecuteSelect(query, parameters);

            if (dt_horaire != null && dt_horaire.Rows.Count > 0)
            {
                DataRow rowH = dt_horaire.Rows[0];
                string dayName = date_jour.Value.DayOfWeek.ToString();

                switch (dayName)
                {
                    case "Friday": s_horaire = rowH["VEN"]?.ToString() ?? ""; break;
                    case "Monday": s_horaire = rowH["LUN"]?.ToString() ?? ""; break;
                    case "Saturday": s_horaire = rowH["SAM"]?.ToString() ?? ""; break;
                    case "Tuesday": s_horaire = rowH["MAR"]?.ToString() ?? ""; break;
                    case "Wednesday": s_horaire = rowH["MER"]?.ToString() ?? ""; break;
                    case "Thursday": s_horaire = rowH["JEU"]?.ToString() ?? ""; break;
                    case "Sunday": s_horaire = rowH["DIM"]?.ToString() ?? ""; break;
                }
            }

            if (!string.IsNullOrEmpty(s_horaire) && s_horaire.Contains("-"))
            {
                string[] partie = s_horaire.Split('-');
                if (partie.Length >= 2)
                {
                    if (TimeSpan.TryParse(partie[0].Trim(), out TimeSpan parsedEntree))
                    {
                        hr_entree = parsedEntree;
                        if (entet2.Columns.Count > 1)
                            entet2.Columns[1].HeaderText = partie[0].Trim();
                    }
                    if (TimeSpan.TryParse(partie[1].Trim(), out TimeSpan parsedSortie))
                    {
                        hr_sortie = parsedSortie;
                        if (entet2.Columns.Count > 5)
                            entet2.Columns[5].HeaderText = partie[1].Trim();
                    }
                }
            }
        }

        // تمريرات اليوم لكل الموظفين في استعلام واحد: ماتريكول => أوقات مرتبة
        private Dictionary<string, List<TimeSpan>> ChargerPointagesDuJour(DateTime date_jr)
        {
            var res = new Dictionary<string, List<TimeSpan>>();

            DataTable dt = ConnectSqlServer.ExecuteSelect(
                @"SELECT MATRI, HEURS_POINTAGE
          FROM CHARGEMENT_POITEUSE
          WHERE DATE_POINTAGE = @jour
          ORDER BY MATRI, HEURS_POINTAGE",
                new SqlParameter("@jour", SqlDbType.Date) { Value = date_jr.Date });

            foreach (DataRow r in dt.Rows)
            {
                string matri = r["MATRI"]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(matri)) continue;

                TimeSpan h;
                if (!TimeSpan.TryParse(r["HEURS_POINTAGE"]?.ToString()?.Trim(), out h)) continue;

                List<TimeSpan> liste;
                if (!res.TryGetValue(matri, out liste))
                {
                    liste = new List<TimeSpan>();
                    res[matri] = liste;
                }
                liste.Add(h);
            }
            return res;
        }

        // غيابات اليوم لكل الموظفين في استعلام واحد: ماتريكول => نص الملاحظة (يجمع عدة سجلات)
        private Dictionary<string, string> ChargerAbsencesDuJour(DateTime date_jr)
        {
            var res = new Dictionary<string, string>();

            DataTable dt = ConnectSqlServer.ExecuteSelect(
                @"SELECT A.MATRI, ISNULL(T.LIB, A.C_CONGE) AS LIB, A.OBS
          FROM [ABS] A
          LEFT JOIN [TYPE_CONGE] T ON A.C_CONGE = T.CODE
          WHERE A.DATE1 <= @jour
            AND ISNULL(A.DATE2, A.DATE1) >= @jour
          ORDER BY A.MATRI, A.H_DEBUT, A.NUM_BON",
                new SqlParameter("@jour", SqlDbType.Date) { Value = date_jr.Date });

            foreach (DataRow r in dt.Rows)
            {
                string matri = r["MATRI"]?.ToString()?.Trim();
                string lib = r["LIB"]?.ToString()?.Trim();
                if (string.IsNullOrEmpty(matri) || string.IsNullOrEmpty(lib)) continue;

                string obs = r["OBS"]?.ToString()?.Trim();
                string texte = string.IsNullOrEmpty(obs) ? lib : lib + " " + obs;

                string existant;
                res[matri] = res.TryGetValue(matri, out existant) ? existant + " | " + texte : texte;
            }
            return res;
        }

        // اسم العطلة الرسمية في هذا اليوم (null إن لم يكن عطلة)
        private string ChargerFerieDuJour(DateTime date_jr)
        {
            DataTable dt = ConnectSqlServer.ExecuteSelect(
                "SELECT LIB FROM JOUR_FERIE WHERE DATE_F = @jour",
                new SqlParameter("@jour", SqlDbType.Date) { Value = date_jr.Date });

            if (dt.Rows.Count == 0) return null;

            string lib = dt.Rows[0]["LIB"]?.ToString()?.Trim();
            return string.IsNullOrEmpty(lib) ? "Jour férié" : lib;
        }

        // تاريخ آخر تحميل (قرارك: قاعدة "Absent" تعتمد التحميل لا آخر تمريرة)
        private DateTime ChargerDateDernierTelechargement()
        {
            DataTable dt = ConnectSqlServer.ExecuteSelect(
                "SELECT MAX(DATE_TELECHARGEMENT) AS d FROM CHARGEMENT_POITEUSE");

            if (dt.Rows.Count > 0 && dt.Rows[0]["d"] != DBNull.Value)
                return Convert.ToDateTime(dt.Rows[0]["d"]).Date;

            return DateTime.MinValue;
        }

        // ماتريكول الموظفين غير الملزمين بالتمرير (poinatge = non)
        private HashSet<string> ChargerNonSoumis()
        {
            var res = new HashSet<string>();

            DataTable dt = ConnectSqlServer.ExecuteSelect(
                "SELECT matricule FROM Personnel WHERE LOWER(LTRIM(RTRIM(ISNULL(poinatge, '')))) = 'non'");

            foreach (DataRow r in dt.Rows)
            {
                string m = r["matricule"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(m)) res.Add(m);
            }
            return res;
        }
        private void AfficherDernierTelechargement()
        {
            string texte = "—";
            int manques = int.MaxValue;     // لا يوجد تحميل = أقصى تنبيه

            DataTable dt = ConnectSqlServer.ExecuteSelect(
                "SELECT MAX(DATE_TELECHARGEMENT) AS d FROM CHARGEMENT_POITEUSE");

            if (dt != null && dt.Rows.Count > 0 && dt.Rows[0]["d"] != DBNull.Value)
            {
                // العمود datetime يخزّن توقيت السيرفر المحلي (GETDATE): لا حاجة لتحويل UTC
                DateTime local = Convert.ToDateTime(dt.Rows[0]["d"]);
                texte = local.ToString("dd/MM/yyyy HH:mm");
                manques = JoursOuvresSansTelechargement(local);
            }

            lb_max_date_telechargement.Text = "Dernier téléchargement : " + texte;

            if (manques == 0)
            {
                lb_max_date_telechargement.Appearance.Options.UseForeColor = false;   // اللون الافتراضي
                lb_max_date_telechargement.ToolTip = null;
            }
            else
            {
                lb_max_date_telechargement.Appearance.ForeColor = manques == 1 ? Color.DarkOrange : Color.Red;
                lb_max_date_telechargement.Appearance.Options.UseForeColor = true;
                lb_max_date_telechargement.ToolTip = manques == int.MaxValue
                    ? "Aucun téléchargement enregistré."
                    : manques + " jour(s) ouvré(s) sans téléchargement : les données peuvent être incomplètes.";
            }
        }

        // عدد أيام العمل (غير الجمعة والسبت) التي مضت بين يوم آخر تحميل واليوم، دون احتسابهما
        private int JoursOuvresSansTelechargement(DateTime dernierLocal)
        {
            int manques = 0;
            for (DateTime d = dernierLocal.Date.AddDays(1); d < DateTime.Today; d = d.AddDays(1))
            {
                if (d.DayOfWeek != DayOfWeek.Friday && d.DayOfWeek != DayOfWeek.Saturday)
                    manques++;
            }
            return manques;
        }
    }
    }
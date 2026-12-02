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
    public partial class Form23 : DevExpress.XtraEditors.XtraForm
    {
        public Form23()
        {
            InitializeComponent();
            ConnectSqlServer.Initialized();   // ← تحميل إعدادات الاتصال
        }

        static public int insertion_modification;  // 0: insertion, 1: modification

        // ============================================================
        //  الأحداث
        // ============================================================
        private void labelControl13_Click(object sender, EventArgs e) { }
        private void dt_au_ValueChanged(object sender, EventArgs e) { }

        private void txt_matricule_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                txt_matricule_Leave(sender, e);
        }

        private void txt_matricule_Leave(object sender, EventArgs e)
        {
            load_personnel_details();
            load_personnel_emploi_temps_data();
        }

        private void Form23_Load(object sender, EventArgs e)
        {
            if (!ConnectSqlServer.OpenConnection())
            {
                XtraMessageBox.Show("فشل الاتصال بقاعدة البيانات.", "خطأ",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }
            load_horaire_travail_data();
        }

        // ============================================================
        //  بيانات الموظف
        // ============================================================
        private void load_personnel_details()
        {
            string matricule = txt_matricule.Text.Trim();
            if (string.IsNullOrEmpty(matricule)) return;

            string query = @"
                SELECT p.nom, p.prenom, f.lib_fonction, a.lib_affect
                FROM Personnel p
                INNER JOIN fonction   f ON p.id_fonction     = f.c_fonct
                INNER JOIN affectation a ON p.id_affectation = a.c_affect
                WHERE p.matricule = @matricule";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@matricule", matricule)
            };

            DataTable dt = ConnectSqlServer.ExecuteSelect(query, parameters);

            if (dt != null && dt.Rows.Count > 0 && dt.Rows[0]["nom"] != DBNull.Value)
            {
                DataRow row = dt.Rows[0];
                string nom = row["nom"]?.ToString() ?? "";
                string prenom = row["prenom"]?.ToString() ?? "";
                txt_nom_prenom.Text = $"{nom} {prenom}".Trim();
            }
            else
            {
                txt_nom_prenom.Text = "";
                XtraMessageBox.Show("المستخدم غير موجود", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ============================================================
        //  ComboBox Horaire
        // ============================================================
        private void load_horaire_travail_data()
        {
            string query = "SELECT code, designation FROM Horaire_Travail ORDER BY designation";
            DataTable dt = ConnectSqlServer.ExecuteSelect(query);

            cb_horaire_travail.DataSource = null;   // ← إعادة تعيين

            if (dt != null && dt.Rows.Count > 0)
            {
                cb_horaire_travail.DisplayMember = "designation";
                cb_horaire_travail.ValueMember = "code";
                cb_horaire_travail.DataSource = dt;
                cb_horaire_travail.SelectedIndex = -1;
            }
        }

        // ============================================================
        //  جدول أوقات الموظف
        // ============================================================
        private void load_personnel_emploi_temps_data()
        {
            string matricule = txt_matricule.Text.Trim();
            if (string.IsNullOrEmpty(matricule))
            {
                tableau_horaire.DataSource = null;
                return;
            }

            string query = @"
                SELECT matri, code, date_du, date_au
                FROM personnel_emploi_temps
                WHERE matri = @matri
                ORDER BY date_du";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@matri", matricule)
            };

            DataTable dt = ConnectSqlServer.ExecuteSelect(query, parameters);

            // ← مهم: امسح البيانات القديمة حتى لو الجديد فارغ
            tableau_horaire.DataSource = (dt != null && dt.Rows.Count > 0) ? dt : null;
        }

        private void tableau_horaire_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (tableau_horaire.CurrentRow == null) return;

            var codeCell = tableau_horaire.CurrentRow.Cells["code"];
            var dateDuCell = tableau_horaire.CurrentRow.Cells["date_du"];
            var dateAuCell = tableau_horaire.CurrentRow.Cells["date_au"];

            if (codeCell.Value == null || codeCell.Value == DBNull.Value) return;
            if (dateDuCell.Value == null || dateDuCell.Value == DBNull.Value) return;
            if (dateAuCell.Value == null || dateAuCell.Value == DBNull.Value) return;

            cb_horaire_travail.SelectedValue = codeCell.Value.ToString();
            dt_du.Value = Convert.ToDateTime(dateDuCell.Value);
            dt_au.Value = Convert.ToDateTime(dateAuCell.Value);

            bt_modifier.Enabled = true;
            bt_enregistrer.Enabled = false;
        }

        // ============================================================
        //  الأزرار
        // ============================================================
        private void bt_ajouter_Click(object sender, EventArgs e)
        {
            insertion_modification = 0;   // إدراج

            txt_matricule.Text = "";
            txt_nom_prenom.Text = "";
            cb_horaire_travail.SelectedIndex = -1;

            txt_matricule.Enabled = true;
            cb_horaire_travail.Enabled = true;
            dt_du.Enabled = false;   // ← حسب السلوك الأصلي
            dt_au.Enabled = true;

            bt_modifier.Enabled = false;
            bt_enregistrer.Enabled = true;

            ActiveControl = txt_matricule;
        }

        private void bt_modifier_Click(object sender, EventArgs e)
        {
            insertion_modification = 1;   // تعديل

            txt_matricule.Enabled = false;
            cb_horaire_travail.Enabled = true;
            dt_du.Enabled = true;
            dt_au.Enabled = true;

            bt_enregistrer.Enabled = true;
        }

        private void bt_enregistrer_Click(object sender, EventArgs e)
        {
            // ---------- التحقق ----------
            if (string.IsNullOrEmpty(txt_matricule.Text.Trim()))
            {
                XtraMessageBox.Show("الرجاء إدخال الرقم التسلسلي", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cb_horaire_travail.SelectedValue == null)
            {
                XtraMessageBox.Show("الرجاء اختيار جدول العمل", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (dt_au.Value.Date < dt_du.Value.Date)
            {
                XtraMessageBox.Show("تاريخ النهاية يجب أن يكون بعد تاريخ البداية.", "تنبيه",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int rows;
            string error;
            bool ok = false;

            // ---------- إدراج ----------
            if (insertion_modification == 0)
            {
                string insertQuery = @"
                    INSERT INTO personnel_emploi_temps (matri, code, date_du, date_au)
                    VALUES (@matri, @code, @date_du, @date_au);";

                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@matri",   txt_matricule.Text.Trim()),
                    new SqlParameter("@code",    cb_horaire_travail.SelectedValue.ToString()),
                    new SqlParameter("@date_du", dt_du.Value.Date),
                    new SqlParameter("@date_au", dt_au.Value.Date)
                };

                ok = ConnectSqlServer.TryExecuteNonQuery(insertQuery, parameters,
                                                         out rows, out error);

                if (ok)
                {
                    XtraMessageBox.Show("تمت إضافة الجدول الزمني بنجاح", "نجاح",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    XtraMessageBox.Show("فشل الإدراج:\n" + error, "خطأ",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }
            // ---------- تعديل ----------
            else if (insertion_modification == 1)
            {
                if (tableau_horaire.CurrentRow == null)
                {
                    XtraMessageBox.Show("الرجاء اختيار سجل من الجدول أولاً.", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var dateDuCell = tableau_horaire.CurrentRow.Cells["date_du"];
                if (dateDuCell.Value == null || dateDuCell.Value == DBNull.Value)
                {
                    XtraMessageBox.Show("لا يمكن تحديد تاريخ البداية الأصلي.", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DateTime originalDateDu = Convert.ToDateTime(dateDuCell.Value).Date;

                string updateQuery = @"
                    UPDATE personnel_emploi_temps
                    SET    code    = @code,
                           date_du = @date_du,
                           date_au = @date_au
                    WHERE  matri   = @matri
                      AND  date_du = @original_date_du;";

                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@code",             cb_horaire_travail.SelectedValue.ToString()),
                    new SqlParameter("@date_du",          dt_du.Value.Date),
                    new SqlParameter("@date_au",          dt_au.Value.Date),
                    new SqlParameter("@matri",            txt_matricule.Text.Trim()),
                    new SqlParameter("@original_date_du", originalDateDu)
                };

                ok = ConnectSqlServer.TryExecuteNonQuery(updateQuery, parameters,
                                                         out rows, out error);

                if (ok && rows > 0)
                {
                    XtraMessageBox.Show("تم تحديث الجدول الزمني بنجاح", "نجاح",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (ok)
                {
                    XtraMessageBox.Show("لم يتم العثور على السجل لتحديثه.", "تنبيه",
                                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    XtraMessageBox.Show("فشل التعديل:\n" + error, "خطأ",
                                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            // ---------- إعادة التهيئة ----------
            vider_champs();
            bt_ajouter.Enabled = true;
            bt_modifier.Enabled = false;
            bt_enregistrer.Enabled = false;

            // إعادة تحميل القائمة
            if (!string.IsNullOrEmpty(txt_matricule.Text.Trim()) == false)
                load_personnel_emploi_temps_data();
        }

        private void vider_champs()
        {
            txt_matricule.Text = "";
            txt_nom_prenom.Text = "";
            cb_horaire_travail.SelectedIndex = -1;
            dt_du.Value = DateTime.Now;
            dt_au.Value = DateTime.Now;
        }
    }
}
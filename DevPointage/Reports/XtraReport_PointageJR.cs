using DevExpress.XtraReports.UI;
using System;
using System.Collections;
using System.ComponentModel;
using System.Drawing;

namespace DevPointage.Reports
{
    public partial class XtraReport_PointageJR : DevExpress.XtraReports.UI.XtraReport
    {
        public XtraReport_PointageJR()
        {
            InitializeComponent();
        }
        public string DernierTelechargement
        {
            get { return lb_dernier_tel.Text; }
            set { lb_dernier_tel.Text = value; }
        }
    }
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace MeaFreeVr
{
    public delegate void InstallWork(Action<int, string> report);

    public sealed class ProgressForm : Form
    {
        private readonly BackgroundWorker _worker;
        private readonly InstallWork _work;
        private readonly Label _stageLabel;
        private readonly Label _percentLabel;
        private readonly ProgressBar _bar;
        private bool _done;
        private Exception _error;

        public Exception Error
        {
            get { return _error; }
        }

        public ProgressForm(string title, string intro, InstallWork work)
        {
            _work = work;
            Text = title;
            ClientSize = new Size(564, 218);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Background;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);

            Label titleLabel = new Label();
            titleLabel.AutoSize = true;
            titleLabel.Location = new Point(24, 20);
            titleLabel.Font = new Font("Segoe UI Semibold", 14f, FontStyle.Regular);
            titleLabel.ForeColor = Theme.Text;
            titleLabel.BackColor = Theme.Background;
            titleLabel.Text = title;
            titleLabel.UseMnemonic = false;

            Label introLabel = new Label();
            introLabel.AutoSize = false;
            introLabel.Location = new Point(26, 54);
            introLabel.Size = new Size(512, 44);
            introLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            introLabel.ForeColor = Theme.Muted;
            introLabel.BackColor = Theme.Background;
            introLabel.Text = intro;
            introLabel.UseMnemonic = false;

            _stageLabel = new Label();
            _stageLabel.AutoSize = false;
            _stageLabel.Location = new Point(26, 108);
            _stageLabel.Size = new Size(430, 20);
            _stageLabel.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            _stageLabel.ForeColor = Theme.Text;
            _stageLabel.BackColor = Theme.Background;
            _stageLabel.Text = "Preparing...";
            _stageLabel.AutoEllipsis = true;
            _stageLabel.UseMnemonic = false;

            _percentLabel = new Label();
            _percentLabel.AutoSize = false;
            _percentLabel.Location = new Point(460, 108);
            _percentLabel.Size = new Size(78, 20);
            _percentLabel.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Regular);
            _percentLabel.ForeColor = Theme.Cyan;
            _percentLabel.BackColor = Theme.Background;
            _percentLabel.Text = "0%";
            _percentLabel.TextAlign = ContentAlignment.MiddleRight;

            _bar = new ProgressBar();
            _bar.Location = new Point(26, 136);
            _bar.Size = new Size(512, 16);
            _bar.Minimum = 0;
            _bar.Maximum = 100;
            _bar.Style = ProgressBarStyle.Continuous;
            _bar.Value = 0;

            Label hint = new Label();
            hint.AutoSize = false;
            hint.Location = new Point(26, 168);
            hint.Size = new Size(512, 20);
            hint.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            hint.ForeColor = Theme.Faint;
            hint.BackColor = Theme.Background;
            hint.Text = "Downloads are checked and cached. Keep this window open until it finishes.";
            hint.UseMnemonic = false;

            Controls.Add(titleLabel);
            Controls.Add(introLabel);
            Controls.Add(_stageLabel);
            Controls.Add(_percentLabel);
            Controls.Add(_bar);
            Controls.Add(hint);

            _worker = new BackgroundWorker();
            _worker.WorkerReportsProgress = true;
            _worker.DoWork += WorkerDoWork;
            _worker.ProgressChanged += WorkerProgressChanged;
            _worker.RunWorkerCompleted += WorkerCompleted;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            _worker.RunWorkerAsync();
        }

        private void WorkerDoWork(object sender, DoWorkEventArgs e)
        {
            try
            {
                _work(delegate(int pct, string message)
                {
                    int clamped = Math.Max(0, Math.Min(100, pct));
                    _worker.ReportProgress(clamped, message);
                });
            }
            catch (Exception ex)
            {
                _error = ex;
                throw;
            }
        }

        private void WorkerProgressChanged(object sender, ProgressChangedEventArgs e)
        {
            int value = Math.Max(0, Math.Min(100, e.ProgressPercentage));
            _bar.Value = value;
            _percentLabel.Text = value + "%";
            if (e.UserState != null)
            {
                _stageLabel.Text = e.UserState.ToString();
            }
        }

        private void WorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            _done = true;
            if (e.Error != null)
            {
                _error = e.Error;
                DialogResult = DialogResult.Abort;
            }
            else
            {
                _bar.Value = 100;
                _percentLabel.Text = "100%";
                DialogResult = DialogResult.OK;
            }
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_done && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }
}

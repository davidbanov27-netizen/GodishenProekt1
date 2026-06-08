using FootballLeague.Models;
using FootballLeague.Services;

namespace FootballLeague.Forms
{
    public partial class ClubsForm : Form
    {
        // Presentation Layer → комуникира само с ClubService (Business Logic)
        private readonly ClubService _service = new();
        private int _selectedId = -1;

        public ClubsForm() { InitializeComponent(); }

        private void ClubsForm_Load(object sender, EventArgs e) { GH.Style(dgvClubs); LoadClubs(); }

        private void LoadClubs()
        {
            try
            {
                dgvClubs.DataSource = _service.GetAll();
                GH.Hide(dgvClubs, "ClubId", "CreatedAt");
                GH.Hdr(dgvClubs, "Name", "Клуб"); GH.Hdr(dgvClubs, "City", "Град");
                lblStatus.Text = $"Клубове: {dgvClubs.RowCount}";
            }
            catch (Exception ex) { Err("Грешка при зареждане", ex); }
        }

        private void dgvClubs_SelectionChanged(object sender, EventArgs e)
        { if (dgvClubs.CurrentRow?.DataBoundItem is Club c) { _selectedId=c.ClubId; txtName.Text=c.Name; txtCity.Text=c.City; } }

        private void btnLoad_Click(object s, EventArgs e) => LoadClubs();

        private void btnAdd_Click(object sender, EventArgs e)
        {
            var result = _service.Add(new Club { Name = txtName.Text, City = txtCity.Text });
            if (result.Success) { LoadClubs(); ClearForm(); lblStatus.Text = $"✔  {result.Message}"; }
            else result.ShowError("Грешка при добавяне");
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (_selectedId == -1) { Warn("Изберете клуб!"); return; }
            var result = _service.Update(new Club { ClubId=_selectedId, Name=txtName.Text, City=txtCity.Text });
            if (result.Success) { LoadClubs(); lblStatus.Text = $"✔  {result.Message}"; }
            else result.ShowError("Грешка при редакция");
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (_selectedId == -1) { Warn("Изберете клуб!"); return; }
            if (MessageBox.Show($"Изтриване на \"{txtName.Text}\"?","Потвърди",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
            var result = _service.Delete(_selectedId);
            if (result.Success) { LoadClubs(); ClearForm(); lblStatus.Text = "✔  Клубът е изтрит."; }
            else result.ShowError("Грешка при изтриване");
        }

        private void btnClear_Click(object s, EventArgs e) => ClearForm();

        private void ClearForm() { txtName.Text=""; txtCity.Text=""; _selectedId=-1; dgvClubs.ClearSelection(); }

        private void Warn(string m) => MessageBox.Show(m,"Внимание",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        private void Err(string m, Exception ex) { MessageBox.Show($"{m}:\n{ex.Message}","Грешка",MessageBoxButtons.OK,MessageBoxIcon.Error); lblStatus.Text=$"✘ {m}"; }
    }
}

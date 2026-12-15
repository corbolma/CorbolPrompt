// CorbolAiForm: le finestre dell'assistente IA comuni alle app Corbol. FILE CONDIVISO, come CorbolAi.cs:
// l'originale è in corbolPrompt. Per ora c'è la tabella dei dati nascosti (segnaposti di Anonymizer).
// I testi passano da AiCore.T (Link.Tr), così ogni app li traduce con i suoi file di lingua.
// C# 5 (csc di .NET Framework 4): niente interpolazione di stringhe né operatori ?. .
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Corbol
{
    // Tabella dei segnaposti di questa sessione: cosa vede il servizio in rete e il valore vero, che resta sul PC.
    // Password e chiavi restano coperte finché l'utente non chiede di vederle.
    public sealed class AnonTableForm : Form
    {
        readonly List<Anonymizer.Entry> entries;
        readonly ListView list = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false, ShowItemToolTips = true };
        readonly CheckBox chSecrets = new CheckBox { AutoSize = true };

        public AnonTableForm(Anonymizer anon)
        {
            entries = anon.Entries();
            Text = AiCore.T("Dati nascosti ai servizi in rete", "Data hidden from online services");
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.White;
            ClientSize = new Size(640, 420);

            var note = new Label
            {
                Location = new Point(16, 12), Size = new Size(608, 64), ForeColor = Color.DimGray, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = anon.Active
                    ? AiCore.T("Il servizio in rete riceve il segnaposto, mai il valore vero. Ci sono i dati del PC e quelli trovati finora nei testi, da quando hai aperto l'app. La tabella sta solo in memoria: si svuota quando chiudi l'app.",
                               "The online service gets the placeholder, never the real value. Here are the PC's data and those found so far in the texts, since you opened the app. The table is only in memory: it is emptied when you close the app.")
                    : AiCore.T("Attenzione: hai scelto di non nascondere i dati personali, quindi ai servizi in rete arrivano i valori veri. Qui sotto i dati del PC che l'app saprebbe nascondere.",
                               "Warning: you chose not to hide personal data, so online services get the real values. Below are the PC's data the app could hide.")
            };
            if (!anon.Active) note.ForeColor = Color.Firebrick;

            list.Location = new Point(16, 80); list.Size = new Size(608, 286);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            list.Columns.Add(AiCore.T("Segnaposto", "Placeholder"), 150);
            list.Columns.Add(AiCore.T("Tipo", "Kind"), 160);
            list.Columns.Add(AiCore.T("Valore vero", "Real value"), 270);

            chSecrets.Text = AiCore.T("Mostra password e chiavi", "Show passwords and keys");
            chSecrets.Location = new Point(16, 382); chSecrets.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            chSecrets.Visible = entries.Any(e => e.Secret);
            chSecrets.CheckedChanged += delegate { Fill(); };

            var close = new Button { Text = AiCore.T("Chiudi", "Close"), Size = new Size(90, 30), Location = new Point(534, 378),
                                     Anchor = AnchorStyles.Bottom | AnchorStyles.Right, DialogResult = DialogResult.Cancel };
            Controls.AddRange(new Control[] { note, list, chSecrets, close });
            AcceptButton = close; CancelButton = close;
            Fill();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            MinimumSize = new Size(Width * 2 / 3, Height * 2 / 3);
            // le colonne di una ListView non seguono da sole la scala dei DPI
            int w = list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            list.Columns[0].Width = w * 26 / 100;
            list.Columns[1].Width = w * 28 / 100;
            list.Columns[2].Width = w - list.Columns[0].Width - list.Columns[1].Width;
        }

        void Fill()
        {
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var e in entries)
            {
                string v = e.Secret && !chSecrets.Checked ? "••••••••" : e.Value.Replace("\r", "").Replace("\n", " ");
                var it = new ListViewItem(new[] { e.Holder, KindName(e.Kind), v });
                it.ToolTipText = v.Length > 300 ? v.Substring(0, 300) + "…" : v;
                list.Items.Add(it);
            }
            list.EndUpdate();
        }

        // Il tipo in parole; quelli aggiunti dalle app e non elencati qui restano con la loro sigla
        static string KindName(string kind)
        {
            switch (kind)
            {
                case "PC": return AiCore.T("Nome di un PC", "PC name");
                case "DOMAIN": return AiCore.T("Dominio", "Domain");
                case "USER": return AiCore.T("Utente di Windows", "Windows user");
                case "NOME_UTENTE": return AiCore.T("Nome completo", "Full name");
                case "SID": return AiCore.T("Identificativo utente", "User identifier");
                case "WIFI": return AiCore.T("Rete Wi-Fi", "Wi-Fi network");
                case "DISPOSITIVO": return AiCore.T("Dispositivo", "Device");
                case "CONDIVISIONE": return AiCore.T("Cartella condivisa", "Shared folder");
                case "HOST": return AiCore.T("Nome in rete", "Network name");
                case "MAC": return AiCore.T("Indirizzo MAC", "MAC address");
                case "DUID": return AiCore.T("Identificativo DHCPv6", "DHCPv6 identifier");
                case "IPV6": return AiCore.T("Indirizzo IPv6", "IPv6 address");
                case "IP_PUB": return AiCore.T("IP pubblico", "Public IP");
                case "IP_LAN": return AiCore.T("IP di casa", "Home IP");
                case "GUID": return AiCore.T("Identificativo", "Identifier");
                case "FILE": return AiCore.T("Nome di un file", "File name");
                case "EMAIL": return AiCore.T("Email", "Email");
                case "TEL": return AiCore.T("Telefono", "Phone");
                case "INDIRIZZO": return AiCore.T("Indirizzo", "Street address");
                case "CF": return AiCore.T("Codice fiscale", "Italian tax code");
                case "PIVA": return AiCore.T("Partita IVA", "VAT number");
                case "CI": return AiCore.T("Carta d'identità", "Identity card");
                case "TESSERA_SAN": return AiCore.T("Tessera sanitaria", "Health card");
                case "PATENTE": return AiCore.T("Patente", "Driving licence");
                case "PASSAPORTO": return AiCore.T("Passaporto", "Passport");
                case "TARGA": return AiCore.T("Targa", "Number plate");
                case "IBAN": return "IBAN";
                case "CARTA": return AiCore.T("Carta di credito", "Credit card");
                case "TOKEN": return AiCore.T("Codice in un indirizzo web", "Code in a web address");
                case "SEGRETO": return AiCore.T("Chiave API", "API key");
                case "PASSWORD": return AiCore.T("Password", "Password");
                case "CHIAVE_PRIVATA": return AiCore.T("Chiave privata", "Private key");
                case "PRIVATO": return AiCore.T("Parola riservata", "Private word");
                default: return kind;
            }
        }
    }
}

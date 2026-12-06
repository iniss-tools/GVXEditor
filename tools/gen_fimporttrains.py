"""Okno Vlaky z tabulky (import vlakov po bodoch trasy): UI/Exchange/FImportTrains.Designer.cs, .resx, .cs.resx.
Navrh pri Segoe UI 9 (7x15).

Okno vzniklo tymto skriptom; kym sa Designer.cs neupravi rucne, zmeny patria sem a okno sa vygeneruje znova.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from formgen import Node, control, generate

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'GVXEditor')
OUT = os.path.join(ROOT, 'UI', 'Exchange')
EH = 'System.EventHandler'
P = 'System.Drawing.Point'
S = 'System.Drawing.Size'
BUTTON = ['MinimumSize = new System.Drawing.Size(88, 27);']


def at(x, y, w, h, index, anchor=None, autosize=False):
    res = {'Location': (f'{x}, {y}', P), 'Size': (f'{w}, {h}', S), 'TabIndex': (str(index), 'int')}
    if anchor:
        res['Anchor'] = (anchor, 'Anchor')
    if autosize:
        res['AutoSize'] = ('True', 'bool')
    return res


def button(name, text, x, index, event=None, cancel=False):
    code = list(BUTTON)
    if cancel:
        code.append('DialogResult = System.Windows.Forms.DialogResult.Cancel;')
    events = [('Click', EH, event)] if event else []
    return control('ExControls.ExButton', name, text=text, code=code, events=events, res=at(x, 6, 88, 27, index, autosize=True))


def flow(name, children, y, h, index, right_to_left=False):
    code = ['FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;'] if right_to_left else []
    return control('System.Windows.Forms.FlowLayoutPanel', name, children=children, code=code,
                   res={'AutoSize': ('True', 'bool'), 'Dock': ('Bottom' if y > 0 else 'Top', 'Dock'), 'Location': (f'0, {y}', P),
                        'Size': (f'980, {h}', S), 'TabIndex': (str(index), 'int'), 'Padding': ('3, 3, 3, 3', 'Padding')})


def label(name, text, x, index, margin_left=3):
    # v radku FlowLayoutPanel bez Top kotvy = zvisle na stred
    return control('System.Windows.Forms.Label', name, text=text, code=[f'Margin = new System.Windows.Forms.Padding({margin_left}, 0, 3, 0);'],
                   res=at(x, 12, 100, 15, index, 'Left', autosize=True))


source = flow('flpSource', [
    button('bClipboard', ('Zo schránky', 'Ze schránky'), 6, 0, 'bClipboard_Click'),
    button('bCsv', ('CSV...', 'CSV...'), 100, 1, 'bCsv_Click'),
    button('bExcel', ('Excel...', 'Excel...'), 194, 2, 'bExcel_Click'),
    label('lEncoding', ('Kódovanie CSV:', 'Kódování CSV:'), 300, 3, margin_left=15),
    control('ExControls.ExComboBox', 'cbEncoding', code=['DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;', 'FormattingEnabled = true;'],
            events=[('SelectedIndexChanged', EH, 'cbEncoding_SelectedIndexChanged')], res=at(400, 8, 160, 23, 4, 'Left')),
    control('ExControls.ExCheckBox', 'cboxHeader', text=('Prvý riadok je hlavička', 'První řádek je hlavička'),
            code=['Checked = true;', 'CheckState = System.Windows.Forms.CheckState.Checked;', 'Margin = new System.Windows.Forms.Padding(15, 3, 3, 3);'],
            events=[('CheckedChanged', EH, 'cboxHeader_CheckedChanged')], res=at(580, 10, 160, 19, 5, 'Left', autosize=True)),
], 0, 39, 0)

hint = control('System.Windows.Forms.Label', 'lHint', text=(
    'Riadok tabuľky je bod trasy vlaku. Typ stĺpca zmeníte kliknutím na hlavičku, bunky môžete pred importom opraviť.',
    'Řádek tabulky je bod trasy vlaku. Typ sloupce změníte kliknutím na hlavičku, buňky můžete před importem opravit.'),
    res={'Dock': ('Top', 'Dock'), 'Location': ('0, 39', P), 'Size': ('980, 24', S), 'TabIndex': ('1', 'int'), 'TextAlign': ('MiddleLeft', 'Align'),
         'Padding': ('6, 0, 0, 0', 'Padding')})

grid = control('System.Windows.Forms.DataGridView', 'dgvData', init=True, events=[
    ('ColumnHeaderMouseClick', 'System.Windows.Forms.DataGridViewCellMouseEventHandler', 'dgvData_ColumnHeaderMouseClick'),
    ('CellValueChanged', 'System.Windows.Forms.DataGridViewCellEventHandler', 'dgvData_CellValueChanged'),
    ('UserDeletedRow', 'System.Windows.Forms.DataGridViewRowEventHandler', 'dgvData_UserDeletedRow'),
    ('CellErrorTextNeeded', 'System.Windows.Forms.DataGridViewCellErrorTextNeededEventHandler', 'dgvData_CellErrorTextNeeded'),
    ('RowErrorTextNeeded', 'System.Windows.Forms.DataGridViewRowErrorTextNeededEventHandler', 'dgvData_RowErrorTextNeeded'),
    ('RowPostPaint', 'System.Windows.Forms.DataGridViewRowPostPaintEventHandler', 'dgvData_RowPostPaint'),
], code=['AllowUserToAddRows = false;', 'AllowUserToResizeRows = false;', 'ContextMenuStrip = this.cmsColumn;',
         'ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;'],
    res={'Dock': ('Fill', 'Dock'), 'Location': ('0, 63', P), 'Size': ('980, 366', S), 'TabIndex': ('2', 'int')})

problems = control('GVXEditor.UI.Controls.ProblemList', 'lbProblems', code=['FormattingEnabled = true;', 'IntegralHeight = false;'],
                   events=[('DoubleClick', EH, 'lbProblems_DoubleClick')],
                   res={'Dock': ('Bottom', 'Dock'), 'Location': ('0, 429', P), 'Size': ('980, 110', S), 'TabIndex': ('3', 'int')})

summary = control('System.Windows.Forms.Label', 'lSummary', code=['AutoEllipsis = true;'],
                  res={'Dock': ('Bottom', 'Dock'), 'Location': ('0, 539', P), 'Size': ('980, 24', S), 'TabIndex': ('4', 'int'),
                       'TextAlign': ('MiddleLeft', 'Align'), 'Padding': ('6, 0, 0, 0', 'Padding')})


def radio(name, text, x, index, checked=False):
    code = ['Checked = true;', 'TabStop = true;'] if checked else []
    return control('ExControls.ExRadioButton', name, text=text, code=code, events=[('CheckedChanged', EH, 'Mode_CheckedChanged')],
                   res=at(x, 8, 200, 19, index, 'Left', autosize=True))


mode = flow('flpMode', [
    label('lMode', ('Vlaky grafikonu:', 'Vlaky grafikonu:'), 6, 0),
    radio('rbUpdate', ('nahradiť vlaky z tabuľky a doplniť nové', 'nahradit vlaky z tabulky a doplnit nové'), 120, 1, checked=True),
    radio('rbReplace', ('nahradiť všetky (vlaky mimo tabuľky zmazať)', 'nahradit všechny (vlaky mimo tabulku smazat)'), 420, 2),
], 563, 33, 5)

buttons = flow('flpButtons', [
    button('bCancel', ('Zrušiť', 'Zrušit'), 889, 1, cancel=True),
    button('bImport', ('Importovať', 'Importovat'), 795, 0, 'bImport_Click'),
], 596, 39, 6, right_to_left=True)

# typ stlpca: polozky doplni kod, otvori sa nad hlavickou stlpca (klik alebo pravy klik)
column_menu = Node('component', 'System.Windows.Forms.ContextMenuStrip', 'cmsColumn',
                   events=[('Opening', 'System.ComponentModel.CancelEventHandler', 'cmsColumn_Opening')],
                   res={'Size': ('61, 4', 'System.Drawing.Size')})

# poradie = ZOrder: Fill prvy (dokuje sa posledny), spodne prvky odspodu (tlacidla posledne = najnizsie)
form = control('System.Windows.Forms.Form', 'FImportTrains', children=[grid, hint, source, problems, summary, mode, buttons],
               events=[('DragDrop', 'System.Windows.Forms.DragEventHandler', 'FImportTrains_DragDrop'),
                       ('DragEnter', 'System.Windows.Forms.DragEventHandler', 'FImportTrains_DragEnter')])

generate(form, 'GVXEditor.UI.Exchange', OUT, 'System.Windows.Forms.Form', form_code=[
    'AllowDrop = true;',
    'AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);',
    'AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;',
    # bez CancelButton: Escape okno nezatvori, opravene bunky sa zahodia len tlacidlom Zrusit
    'ClientSize = new System.Drawing.Size(980, 635);',
    'MinimizeBox = false;',
    'MinimumSize = new System.Drawing.Size(720, 480);',
    'ShowIcon = false;',
    'ShowInTaskbar = false;',
    'StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;',
], form_res={}, form_text=('Vlaky z tabuľky', 'Vlaky z tabulky'), components=[column_menu])
print('ok')

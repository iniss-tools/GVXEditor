"""Okno vyberu, s cim porovnat vybrany grafikon: UI/Compare/FCompareSource.Designer.cs, .resx, .cs.resx.
Navrh pri Segoe UI 9 (7x15).

Okno vzniklo tymto skriptom; kym sa Designer.cs neupravi rucne, zmeny patria sem a okno sa vygeneruje znova.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from formgen import control, generate

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'GVXEditor')
OUT = os.path.join(ROOT, 'UI', 'Compare')
EH = 'System.EventHandler'
P = 'System.Drawing.Point'
S = 'System.Drawing.Size'
TLR = 'Top, Left, Right'
LIST = ['DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;', 'FormattingEnabled = true;']


def at(x, y, w, h, index, anchor=None, autosize=False):
    res = {'Location': (f'{x}, {y}', P), 'Size': (f'{w}, {h}', S), 'TabIndex': (str(index), 'int')}
    if anchor:
        res['Anchor'] = (anchor, 'Anchor')
    if autosize:
        res['AutoSize'] = ('True', 'bool')
    return res


def radio(name, text, y, index, checked=False):
    code = ['Checked = true;', 'TabStop = true;'] if checked else []
    return control('ExControls.ExRadioButton', name, text=text, code=code, events=[('CheckedChanged', EH, 'Source_CheckedChanged')],
                   res=at(12, y, 200, 19, index, autosize=True))


children = [
    control('System.Windows.Forms.Label', 'lTitle', text=('Porovnať vybraný grafikon s:', 'Porovnat vybraný grafikon s:'),
            res=at(9, 12, 170, 15, 0, autosize=True)),
    radio('rbSaved', ('uloženým stavom (bez neuložených zmien)', 'uloženým stavem (bez neuložených změn)'), 38, 1, checked=True),
    radio('rbGroup', ('iným grafikonom tejto inštalácie:', 'jiným grafikonem této instalace:'), 66, 2),
    control('ExControls.ExComboBox', 'cboGroup', code=LIST, res=at(30, 89, 470, 23, 3, TLR)),
    radio('rbFolder', ('grafikonom inej inštalácie alebo zálohy:', 'grafikonem jiné instalace nebo zálohy:'), 124, 4),
    control('ExControls.ExTextBox', 'tbFolder', events=[('Leave', EH, 'tbFolder_Leave')], res=at(30, 147, 434, 23, 5, TLR)),
    control('ExControls.ExButton', 'bBrowse', text=('...', '...'), events=[('Click', EH, 'bBrowse_Click')], res=at(470, 146, 30, 25, 6, 'Top, Right')),
    control('System.Windows.Forms.Label', 'lFolderGroup', text=('Grafikon:', 'Grafikon:'), res=at(30, 182, 58, 15, 7, autosize=True)),
    control('ExControls.ExComboBox', 'cboFolderGroup', code=LIST, res=at(110, 178, 390, 23, 8, TLR)),
    control('System.Windows.Forms.Label', 'lScope', text=('Porovnať:', 'Porovnat:'), res=at(9, 222, 60, 15, 9, autosize=True)),
    control('ExControls.ExComboBox', 'cboScope', code=LIST, res=at(110, 218, 390, 23, 10, TLR)),
    control('ExControls.ExCheckBox', 'cboxSettings', text=('Porovnať aj nastavenie (koľaje, typy hlásení, tabule, kód...)',
                                                           'Porovnat i nastavení (koleje, typy hlášení, tabule, kód...)'),
            code=['Checked = true;', 'CheckState = System.Windows.Forms.CheckState.Checked;'], res=at(12, 254, 380, 19, 11, autosize=True)),
]


def bottom_button(name, text, x, index, event=None, cancel=False):
    code = ['MinimumSize = new System.Drawing.Size(88, 27);']
    if cancel:
        code.append('DialogResult = System.Windows.Forms.DialogResult.Cancel;')
    events = [('Click', EH, event)] if event else []
    return control('ExControls.ExButton', name, text=text, code=code, events=events, res=at(x, 6, 88, 27, index, autosize=True))


buttons = control('System.Windows.Forms.FlowLayoutPanel', 'flpButtons', children=[
    bottom_button('bCancel', ('Zrušiť', 'Zrušit'), 421, 1, cancel=True),
    bottom_button('bOK', ('Porovnať', 'Porovnat'), 327, 0, 'bOK_Click'),
], code=['FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;'],
    res={'AutoSize': ('True', 'bool'), 'Dock': ('Bottom', 'Dock'), 'Location': ('0, 289', P), 'Size': ('512, 39', S), 'TabIndex': ('12', 'int'),
         'Padding': ('3, 3, 3, 3', 'Padding')})

form = control('System.Windows.Forms.Form', 'FCompareSource', children=list(reversed(children)) + [buttons])

generate(form, 'GVXEditor.UI.Compare', OUT, 'System.Windows.Forms.Form', form_code=[
    'AcceptButton = this.bOK;',
    'AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);',
    'AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;',
    'CancelButton = this.bCancel;',
    'ClientSize = new System.Drawing.Size(512, 328);',
    'FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;',
    'MaximizeBox = false;',
    'MinimizeBox = false;',
    'ShowIcon = false;',
    'ShowInTaskbar = false;',
    'StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;',
], form_res={}, form_text=('Porovnať grafikony', 'Porovnat grafikony'))
print('ok')

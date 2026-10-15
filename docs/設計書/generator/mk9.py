import os, re
os.chdir(os.path.dirname(os.path.abspath(__file__)))
s = open('build7.js', encoding='utf-8').read()
rd = lambda f: open(f, encoding='utf-8').read()

def rep(a, b):
    global s
    assert a in s, a[:80]
    s = s.replace(a, b, 1)

def cut(a, b, new):
    global s
    i = s.index(a); j = s.index(b)
    s = s[:i] + new + s[j:]

# header
rep('// 再雇用支援 再設計 — 設計書・構成図 (図を中心に、文字は端的に) — レビュー反映版', '// 再雇用支援 再設計 — ベンダー向け 見積依頼 (設計書の図を同梱)')
rep('const OUT = process.argv[2] || "deck7.pptx";', 'const OUT = process.argv[2] || "deck9.pptx";')
rep('make({ title: "再雇用支援 設計書・構成図", subject: "Power Apps (画面 3)・Power Automate (フロー 9)・SharePoint リスト (10) + ライブラリ (2)", footer: "再雇用支援 設計書・構成図 (Office 365 E1 の範囲)" });',
    'make({ title: "再雇用支援 構築のお見積りのご依頼", subject: "Power Apps 画面 3・Power Automate フロー 9・SharePoint リスト 10 + ライブラリ 2 (Office 365 E1 の範囲)", footer: "再雇用支援 構築のお見積りのご依頼 (再設計版)" });')

# 1 章: 表紙〜記号 を差し替え (記号の凡例は残す)
i = s.index('  /* ============================================================ 1. 範囲と前提 */')
j = s.index('  {\n    const s = content("この文書の記号", "範囲と前提");')
s = s[:i] + rd('rfq9_intro.js') + s[j:]
# 記号スライドの節名
s = s.replace('content("この文書の記号", "範囲と前提")', 'content("この資料の記号", "1 ご依頼")')

# 2 章: 設計の節名
secmap = {'構成図': '2 設計: 構成図', '画面設計': '2 設計: 画面', 'リスト設計': '2 設計: リスト', '権限設計': '2 設計: 権限', 'フロー設計': '2 設計: フロー', 'CSV 取り込み・移行・環境': '2 設計: CSV・移行・環境', '運用と注意': '4 参考'}
for k, v in secmap.items():
    s = s.replace('pres.addSection({ title: "%s" });' % k, 'pres.addSection({ title: "%s" });' % v)
    s = s.replace(', "%s");' % k, ', "%s");' % v)
    s = s.replace('"%s")' % k, '"%s")' % v)
# perm.add の節名
s = s.replace('perm.add(ctx, "apps", "権限設計")', 'perm.add(ctx, "apps", "2 設計: 権限")')
# section() の見出し文言
rep('section("構成図", "全体の構成・誰が何を見られるか・読む経路と書く経路・作るものの数", "2 設計: 構成図");', 'section("2 設計 (合意済み)", "構成図・画面・リスト・権限・フロー・CSV と移行・環境。この設計どおりに作る前提でお見積りください", "2 設計: 構成図");')
rep('section("画面設計", "画面は 3 つ。役割 1 つ = 画面 1 つ。他の役割の操作はその画面に存在しない", "2 設計: 画面");', '')
rep('section("リスト設計", "リスト 10 + ライブラリ 2。各リストに何が入り、誰が見られて、誰が書くか", "2 設計: リスト");', '')
rep('section("権限設計", "見えてはいけないものが、リストを直接開いても見えないこと。付けるのはフロー、人は付けない", "2 設計: 権限");', '')
rep('section("フロー設計", "Power Automate 9 本 (画面から呼ぶ 7 + CSV 取込 1 + グループ同期 1)。状態の遷移表・通知表・1 本ごとの目的・概要・処理詳細", "2 設計: フロー");', '')

# 3 章: 見積のご依頼 を「運用と注意」(4 参考) の前に入れる
rep('  /* ============================================================ 8. 運用と注意 */', rd('rfq9_main.js') + '\n  /* ============================================================ 4. 参考 */')
rep('const s = content("手作業の一覧 (見積の対象外・運用)", "4 参考");', 'const s = content("手作業の一覧 (運用。見積の対象外)", "4 参考");')
rep('H.sources(SRC2.ALL, "運用と注意", 10, "2026-10-12・10-15");', 'H.sources(SRC2.ALL, "4 参考", 10, "2026-10-12・10-15");')
# 最後に 4 参考 の節を明示
rep('  /* ============================================================ 4. 参考 */', '  /* ============================================================ 4. 参考 */\n  pres.addSection({ title: "4 参考" });')
# 既に "4 参考" の addSection が後ろに出るので重複を 1 つ消す
s = s.replace('  pres.addSection({ title: "4 参考" });\n  {\n    const s = content("手作業の一覧', '  {\n    const s = content("手作業の一覧', 1)
open('build9.js', 'w', encoding='utf-8').write(s)
print('ok', s.count('addSection'))

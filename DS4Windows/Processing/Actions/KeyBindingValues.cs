using DS4Windows.Core.Settings;

namespace DS4Windows.Processing.Actions
{
    /// <summary>
    /// Key の出力が受け取る「解釈済みの値」。
    /// 設定（SA タブの <c>SpecialAction.details</c>／<c>keyType</c>、のちに Controls タブの割り当て）から何を出すかを決める解釈は変換層（ビルダー）が行い、
    /// 出力（<see cref="KeyOutputAction"/>）は、この値を実行するだけにする。
    /// </summary>
    public readonly struct KeyBindingValues
    {
        public KeyBindingValues(ushort logicalKey, bool scanCode, bool toggle, uint aliasKey = 0, bool suppressSpecialActionLogs = false)
        {
            LogicalKey = logicalKey;
            ScanCode = scanCode;
            Toggle = toggle;
            AliasKey = aliasKey;
            SuppressSpecialActionLogs = suppressSpecialActionLogs;
        }

        /// <summary>
        /// 別名キー（Controls タブの <c>actionAlias</c>）。<c>RefreshActionAlias</c> で <c>OutputKBMMapping.GetRealEventKey</c> により
        /// 変換済みのネイティブキー。0 以外ならそのままネイティブキーとして使い（二重変換しない）、0 なら論理キーから求める。SA タブは 0。
        /// </summary>
        public uint AliasKey { get; }

        /// <summary>
        /// 真なら、SA タブ形式の Debug／Trace ログ（<c>SpecialAction KEY entry</c> など）を出さない。
        /// 旧経路の Controls タブの Key は、これらを出していなかったため（Controls タブは真）。
        /// </summary>
        public bool SuppressSpecialActionLogs { get; }

        /// <summary>論理キー（<c>details</c> が数値として読めなければ 0）。</summary>
        public ushort LogicalKey { get; }

        /// <summary>ScanCode の指定（<c>keyType</c> の <see cref="DS4KeyType.ScanCode"/>）。</summary>
        public bool ScanCode { get; }

        /// <summary>Toggle の指定（<c>keyType</c> の <see cref="DS4KeyType.Toggle"/>。ログの出し分け用。Press／Toggle の実際の動作は <c>KeyButtonActionController</c> が決める）。</summary>
        public bool Toggle { get; }
    }
}

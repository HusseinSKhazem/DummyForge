(function () {
  let monacoReady = null;
  const editors = new Map();

  function hasLoader() { return typeof window.require !== 'undefined' && typeof window.require.config === 'function'; }

  function loadMonaco() {
    if (monacoReady) return monacoReady;
    monacoReady = new Promise((resolve, reject) => {
      if (!hasLoader()) { reject(new Error('AMD loader unavailable')); return; }
      try {
        require.config({ paths: { vs: 'https://cdn.jsdelivr.net/npm/monaco-editor@0.52.0/min/vs' } });
        require(['vs/editor/editor.main'], () => {
          monaco.editor.defineTheme('dummyforge-dark', {
            base: 'vs-dark', inherit: true, rules: [],
            colors: {
              'editor.background': '#111114',
              'editor.foreground': '#e8e8ea',
              'editorLineNumber.foreground': '#5e5e66',
              'editorLineNumber.activeForeground': '#8a8a93',
              'editor.lineHighlightBackground': '#17171c',
              'editor.selectionBackground': '#34343d',
              'editorCursor.foreground': '#4f7cff',
              'editorIndentGuide.background1': '#1d1d24',
              'editorGutter.background': '#0e0e11',
              'editorWidget.background': '#17171c',
              'editorWidget.border': '#26262d'
            }
          });
          resolve(monaco);
        }, (err) => reject(err));
      } catch (e) { reject(e); }
    });
    return monacoReady;
  }

  window.dfMonaco = {
    create: async function (host, value, dotnetRef) {
      try {
        await loadMonaco();
      } catch (e) {
        return null;
      }
      while (host && host.firstChild) host.removeChild(host.firstChild);
      const editor = monaco.editor.create(host, {
        value: value || '',
        language: 'json',
        theme: 'dummyforge-dark',
        fontSize: 13,
        fontFamily: "'JetBrains Mono', monospace",
        minimap: { enabled: false },
        scrollBeyondLastLine: false,
        smoothScrolling: true,
        automaticLayout: true,
        formatOnPaste: true,
        renderLineHighlight: 'gutter',
        padding: { top: 8, bottom: 8 },
        tabSize: 2,
        scrollbar: { vertical: 'auto', horizontal: 'auto', useShadows: false, verticalScrollbarSize: 10, horizontalScrollbarSize: 10 }
      });
      const id = host.dataset.dfMonacoId = 'm_' + Math.random().toString(36).slice(2);
      editors.set(id, { editor, dotnetRef });
      editor.onDidChangeModelContent(() => {
        if (dotnetRef) dotnetRef.invokeMethodAsync('OnEditorChange', editor.getValue()).catch(() => {});
      });
      return id;
    },
    setValue: function (id, value) {
      const e = editors.get(id);
      if (e && e.editor.getValue() !== value) e.editor.setValue(value || '');
    },
    format: async function (id) {
      const e = editors.get(id);
      if (!e) return null;
      try {
        const parsed = JSON.parse(e.editor.getValue());
        const formatted = JSON.stringify(parsed, null, 2);
        e.editor.setValue(formatted);
        return formatted;
      } catch (err) {
        try { await e.editor.getAction('editor.action.formatDocument')?.run(); } catch {}
        return e.editor.getValue();
      }
    },
    dispose: function (id) {
      const e = editors.get(id);
      if (e) { try { e.editor.dispose(); } catch {} editors.delete(id); }
    },
    formatJsonString: function (text) {
      try { return JSON.stringify(JSON.parse(text), null, 2); } catch { return null; }
    }
  };
})();

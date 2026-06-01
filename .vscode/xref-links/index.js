const vscode = require('vscode');

exports.activate = function (context) {
  // Register a DocumentLinkProvider so Ctrl+click on <xref:...> in the editor works
  const linkProvider = vscode.languages.registerDocumentLinkProvider(
    { language: 'markdown' },
    {
      provideDocumentLinks(document) {
        const links = [];
        const text = document.getText();
        const regex = /<xref:([^>]+)>/g;
        let match;
        while ((match = regex.exec(text)) !== null) {
          const fqn = match[1].replace(/(%2A|\*)$/, '');
          const url = `https://learn.microsoft.com/dotnet/api/${fqn.toLowerCase()}`;
          const startPos = document.positionAt(match.index);
          const endPos = document.positionAt(match.index + match[0].length);
          const range = new vscode.Range(startPos, endPos);
          links.push(new vscode.DocumentLink(range, vscode.Uri.parse(url)));
        }
        return links;
      }
    }
  );
  context.subscriptions.push(linkProvider);

  // Also extend the markdown preview
  return {
    extendMarkdownIt(md) {
      md.inline.ruler.before('autolink', 'xref', function (state, silent) {
        const start = state.pos;

        if (state.src.charCodeAt(start) !== 0x3C /* < */) return false;
        const slice = state.src.slice(start);
        const match = slice.match(/^<xref:([^>]+)>/);
        if (!match) return false;

        if (!silent) {
          const fqn = match[1];
          const cleanFqn = fqn.replace(/(%2A|\*)$/, '');
          const shortName = cleanFqn.split('.').pop();
          const url = `https://learn.microsoft.com/dotnet/api/${cleanFqn.toLowerCase()}`;

          const tokenOpen = state.push('link_open', 'a', 1);
          tokenOpen.attrs = [['href', url]];
          tokenOpen.markup = 'xref';

          const tokenCode = state.push('code_inline', 'code', 0);
          tokenCode.content = shortName;
          tokenCode.markup = '`';

          state.push('link_close', 'a', -1);
        }

        state.pos += match[0].length;
        return true;
      });

      return md;
    }
  };
};

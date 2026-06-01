const vscode = require('vscode');

exports.activate = function (context) {
  // Register a DocumentLinkProvider that resolves xref: URIs to learn.microsoft.com
  const linkProvider = vscode.languages.registerDocumentLinkProvider(
    { language: 'markdown' },
    {
      provideDocumentLinks(document) {
        const links = [];
        const text = document.getText();

        // Match any xref:... URI (whether bare in <xref:...> or inside parens in [text](xref:...))
        const xrefRegex = /xref:([^)>\s]+)/g;
        let match;
        while ((match = xrefRegex.exec(text)) !== null) {
          const fqn = match[1].replace(/(%2A|\*)$/, '');
          const url = `https://learn.microsoft.com/dotnet/api/${fqn.toLowerCase()}`;
          const startPos = document.positionAt(match.index);
          const endPos = document.positionAt(match.index + match[0].length);
          const range = new vscode.Range(startPos, endPos);
          const link = new vscode.DocumentLink(range, vscode.Uri.parse(url));
          link.tooltip = url;
          links.push(link);
        }

        return links;
      }
    }
  );
  context.subscriptions.push(linkProvider);

  // Also extend the markdown preview
  return {
    extendMarkdownIt(md) {
      // Handle bare <xref:...> before the autolink rule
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

      // Resolve xref: hrefs in [text](xref:...) links for the preview
      const defaultLinkOpen = md.renderer.rules.link_open ||
        function (tokens, idx, options, env, self) { return self.renderToken(tokens, idx, options); };

      md.renderer.rules.link_open = function (tokens, idx, options, env, self) {
        const hrefIndex = tokens[idx].attrIndex('href');
        if (hrefIndex >= 0) {
          const href = tokens[idx].attrs[hrefIndex][1];
          const match = href.match(/^xref:(.+)$/);
          if (match) {
            const fqn = match[1].replace(/(%2A|\*)$/, '');
            tokens[idx].attrs[hrefIndex][1] = `https://learn.microsoft.com/dotnet/api/${fqn.toLowerCase()}`;
          }
        }
        return defaultLinkOpen(tokens, idx, options, env, self);
      };

      return md;
    }
  };
};

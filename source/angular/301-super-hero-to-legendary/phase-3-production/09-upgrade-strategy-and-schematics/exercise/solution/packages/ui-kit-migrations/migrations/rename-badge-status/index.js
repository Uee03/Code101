'use strict';

// Rename the deprecated "status" input of <kit-badge> to "state" in every HTML template of the project.
// A schematic is a function that receives a virtual copy of the project (the Tree) and edits it; the CLI writes the result.
const TAG = /<kit-badge\b[^>]*>/g;
const ATTRIBUTE = /(\s)(\[?)status(\]?=)/g;

function renameBadgeStatus() {
  return (tree, context) => {
    let changed = 0;
    tree.visit((path) => {
      // Templates live in .html files or inline in a component's .ts file.
      const hasTemplate = path.endsWith('.html') || path.endsWith('.ts');
      if (!hasTemplate || path.includes('/node_modules/')) {
        return;
      }
      const buffer = tree.read(path);
      if (!buffer) {
        return;
      }
      const before = buffer.toString('utf-8');
      const after = before.replace(TAG, (tag) => tag.replace(ATTRIBUTE, '$1$2state$3'));
      if (after !== before) {
        tree.overwrite(path, after);
        changed += 1;
        context.logger.info(`kit-badge: renamed status to state in ${path}`);
      }
    });
    context.logger.info(`kit-badge migration finished: ${changed} file(s) changed.`);
  };
}

exports.renameBadgeStatus = renameBadgeStatus;

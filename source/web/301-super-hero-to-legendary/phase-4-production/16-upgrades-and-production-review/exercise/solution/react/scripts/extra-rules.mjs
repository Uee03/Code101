export const extraRules = [
  {
    id: 'react19-create-factory',
    severity: 'error',
    set: 'upgrade',
    message: 'createFactory was removed: use JSX',
    test: (line) => /\bcreateFactory\(/.test(line),
  },
];

export const extraRules = [
  {
    id: 'react19-create-factory',
    severity: 'error',
    set: 'upgrade',
    message: 'createFactory was removed: use JSX',
    // TODO 1: return true for lines that call createFactory(...).
    test: () => false,
  },
];

import React from 'react';

const div = React.createFactory('div');

export default function Box() {
  return div({ className: 'box' }, 'Hello');
}

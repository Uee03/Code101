import React from 'react';
import PropTypes from 'prop-types';

function Greeting({ name }) {
  return <p>Hello, {name}</p>;
}

Greeting.propTypes = { name: PropTypes.string };
Greeting.defaultProps = { name: 'friend' };

export default Greeting;

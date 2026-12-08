import React from 'react';
import ReactDOM from 'react-dom';

export default class Focus extends React.Component {
  componentDidMount() {
    ReactDOM.findDOMNode(this).focus();
  }

  render() {
    return <input ref="field" />;
  }
}

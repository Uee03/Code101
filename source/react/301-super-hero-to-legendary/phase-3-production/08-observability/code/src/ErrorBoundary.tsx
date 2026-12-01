import { Component, type ReactNode } from 'react';

type ErrorBoundaryProps = { children: ReactNode; onReset?: () => void };
type ErrorBoundaryState = { failed: boolean };

// Shows a fallback. Reporting happens once, in the root options (see main.tsx).
export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { failed: false };

  static getDerivedStateFromError(): ErrorBoundaryState {
    return { failed: true };
  }

  reset = () => {
    this.setState({ failed: false });
    this.props.onReset?.();
  };

  render() {
    if (this.state.failed) {
      return (
        <div role="alert">
          <p>Something went wrong in this part of the page. The problem was reported.</p>
          <button type="button" onClick={this.reset}>
            Try again
          </button>
        </div>
      );
    }
    return this.props.children;
  }
}

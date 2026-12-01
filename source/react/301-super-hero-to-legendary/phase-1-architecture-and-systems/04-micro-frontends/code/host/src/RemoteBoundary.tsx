import { Component, type ErrorInfo, type ReactNode } from 'react';

type RemoteBoundaryProps = { name: string; children: ReactNode };
type RemoteBoundaryState = { failed: boolean };

export class RemoteBoundary extends Component<RemoteBoundaryProps, RemoteBoundaryState> {
  state: RemoteBoundaryState = { failed: false };

  static getDerivedStateFromError(): RemoteBoundaryState {
    return { failed: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error(`Remote "${this.props.name}" failed`, error, info.componentStack);
  }

  render() {
    if (this.state.failed) {
      return (
        <p role="alert">
          The {this.props.name} part is not available right now. The rest of the page still works.
        </p>
      );
    }
    return this.props.children;
  }
}

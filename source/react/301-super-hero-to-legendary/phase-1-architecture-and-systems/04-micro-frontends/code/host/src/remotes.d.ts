declare module 'tasksRemote/TaskWidget' {
  import type { ComponentType } from 'react';

  const TaskWidget: ComponentType<{
    teamName: string;
    onCountChange?: (openCount: number) => void;
  }>;
  export default TaskWidget;
}

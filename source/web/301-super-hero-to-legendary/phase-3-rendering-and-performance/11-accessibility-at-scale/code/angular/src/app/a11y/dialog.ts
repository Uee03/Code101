import { ChangeDetectionStrategy, Component, ElementRef, input, output, viewChild } from '@angular/core';

let nextId = 0;

// Built on the native <dialog>: the browser provides the focus trap, Escape, the backdrop and the return of focus.
@Component({
  selector: 'ds-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <dialog #dialog [attr.aria-labelledby]="titleId" (close)="closed.emit()">
      <header>
        <h2 [id]="titleId">{{ heading() }}</h2>
        <button type="button" (click)="close()">Close</button>
      </header>
      <ng-content />
    </dialog>
  `,
  styles: `
    dialog {
      inline-size: min(32rem, 90vw);
      padding: 1rem;
      border: 2px solid CanvasText;
      border-radius: 0.5rem;
    }

    dialog::backdrop {
      background: rgb(0 0 0 / 0.5);
    }

    header {
      position: static;
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0;
      border: 0;
    }

    h2 {
      margin: 0;
      font-size: 1.25rem;
    }
  `
})
export class DsDialog {
  readonly heading = input.required<string>();
  readonly closed = output<void>();

  protected readonly titleId = `ds-dialog-title-${nextId++}`;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  open(): void {
    const element = this.dialog().nativeElement;
    if (!element.open) {
      element.showModal();
    }
  }

  close(): void {
    this.dialog().nativeElement.close();
  }
}

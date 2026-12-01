import { ChangeDetectionStrategy, Component, signal } from '@angular/core';

@Component({
  selector: 'app-comments',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="comments-heading">
      <h2 id="comments-heading">Comments</h2>
      <ul>
        @for (comment of comments(); track $index) {
          <li>{{ comment }}</li>
        } @empty {
          <li>No comments yet.</li>
        }
      </ul>
      <label for="new-comment">New comment</label>
      <input id="new-comment" #box />
      <button type="button" (click)="add(box)">Add</button>
    </section>
  `
})
export class Comments {
  protected readonly comments = signal<string[]>([]);

  protected add(box: HTMLInputElement): void {
    const text = box.value.trim();
    if (text) {
      this.comments.update((list) => [...list, text]);
      box.value = '';
    }
  }
}

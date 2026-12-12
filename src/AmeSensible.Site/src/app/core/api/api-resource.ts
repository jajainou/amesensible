import { computed, Signal } from '@angular/core';
import { rxResource, RxResourceOptions } from '@angular/core/rxjs-interop';

export interface ApiResource<T> {
  /** The loaded value, undefined while loading or after a failure. */
  readonly value: Signal<T | undefined>;
  readonly isLoading: Signal<boolean>;
  readonly error: Signal<Error | undefined>;
  set(value: T): void;
  reload(): boolean;
}

/**
 * `rxResource` whose value can be read after a failure: Angular throws in that case, which broke the
 * pages before they could show their error message.
 */
export function apiResource<T, R>(options: RxResourceOptions<T, R>): ApiResource<T> {
  const resource = rxResource(options);
  return {
    value: computed(() => (resource.hasValue() ? (resource.value() as T) : undefined)),
    isLoading: resource.isLoading,
    error: resource.error,
    set: (value) => resource.set(value),
    reload: () => resource.reload(),
  };
}

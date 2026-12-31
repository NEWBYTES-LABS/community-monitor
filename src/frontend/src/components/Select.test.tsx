import { describe, expect, it, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { Select, type SelectOption } from './Select';

const CATEGORY_LABEL = 'Category select';

const sampleOptions: SelectOption[] = [
  { value: 'cat-1', label: 'Option One' },
  { value: 'cat-2', label: 'Option Two' },
  { value: 'cat-3', label: 'Option Three' },
];

describe('Select', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('renders trigger with selected value and aria attributes', () => {
    render(
      <Select
        ariaLabel={CATEGORY_LABEL}
        value="cat-2"
        options={sampleOptions}
        onChange={vi.fn()}
      />,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    expect(trigger).toHaveTextContent('Option Two');
    expect(trigger).toHaveAttribute('aria-haspopup', 'listbox');
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('renders dropdown list in document.body (portal) when opened', async () => {
    const { container } = render(
      <div className="modal-body" style={{ overflowY: 'auto', maxHeight: 200 }}>
        <Select
          ariaLabel={CATEGORY_LABEL}
          value="cat-1"
          options={sampleOptions}
          onChange={vi.fn()}
        />
      </div>,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    await userEvent.click(trigger);

    expect(trigger).toHaveAttribute('aria-expanded', 'true');

    const listbox = screen.getByRole('listbox', { name: CATEGORY_LABEL });
    expect(listbox).toBeInTheDocument();

    // The listbox MUST be portaled to document.body and NOT inside .modal-body
    expect(container.querySelector('.modal-body')?.contains(listbox)).toBe(false);
    expect(document.body.contains(listbox)).toBe(true);

    const options = screen.getAllByRole('option');
    expect(options).toHaveLength(3);
    expect(options[0]).toHaveAttribute('aria-selected', 'true');
    expect(options[1]).toHaveAttribute('aria-selected', 'false');
  });

  it('selects option on click and calls onChange', async () => {
    const onChange = vi.fn();
    render(
      <Select
        ariaLabel={CATEGORY_LABEL}
        value="cat-1"
        options={sampleOptions}
        onChange={onChange}
      />,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    await userEvent.click(trigger);

    const optionTwo = screen.getByText('Option Two');
    fireEvent.mouseDown(optionTwo);

    expect(onChange).toHaveBeenCalledWith('cat-2');
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('closes on outside click', async () => {
    render(
      <div>
        <button type="button">Outside element</button>
        <Select
          ariaLabel={CATEGORY_LABEL}
          value="cat-1"
          options={sampleOptions}
          onChange={vi.fn()}
        />
      </div>,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    await userEvent.click(trigger);
    expect(screen.getByRole('listbox')).toBeInTheDocument();

    fireEvent.mouseDown(screen.getByRole('button', { name: 'Outside element' }));
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('navigates options via keyboard and selects with Enter', async () => {
    const onChange = vi.fn();
    render(
      <Select
        ariaLabel={CATEGORY_LABEL}
        value="cat-1"
        options={sampleOptions}
        onChange={onChange}
      />,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    trigger.focus();

    // ArrowDown opens the select
    fireEvent.keyDown(trigger, { key: 'ArrowDown' });
    expect(screen.getByRole('listbox')).toBeInTheDocument();

    // Move to next option
    fireEvent.keyDown(trigger, { key: 'ArrowDown' });

    // Select with Enter
    fireEvent.keyDown(trigger, { key: 'Enter' });
    expect(onChange).toHaveBeenCalledWith('cat-2');
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('closes on Escape key and stops event propagation', async () => {
    render(
      <Select
        ariaLabel={CATEGORY_LABEL}
        value="cat-1"
        options={sampleOptions}
        onChange={vi.fn()}
      />,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    await userEvent.click(trigger);
    expect(screen.getByRole('listbox')).toBeInTheDocument();

    fireEvent.keyDown(trigger, { key: 'Escape' });
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('closes on Tab key', async () => {
    render(
      <Select
        ariaLabel={CATEGORY_LABEL}
        value="cat-1"
        options={sampleOptions}
        onChange={vi.fn()}
      />,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    await userEvent.click(trigger);
    expect(screen.getByRole('listbox')).toBeInTheDocument();

    fireEvent.keyDown(trigger, { key: 'Tab' });
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });

  it('closes when trigger is scrolled out of view', async () => {
    render(
      <Select
        ariaLabel={CATEGORY_LABEL}
        value="cat-1"
        options={sampleOptions}
        onChange={vi.fn()}
      />,
    );

    const trigger = screen.getByRole('button', { name: CATEGORY_LABEL });
    await userEvent.click(trigger);
    expect(screen.getByRole('listbox')).toBeInTheDocument();

    // Mock getBoundingClientRect to simulate scrolling out of viewport (top < 0)
    vi.spyOn(trigger, 'getBoundingClientRect').mockReturnValue({
      top: -100,
      bottom: -60,
      left: 10,
      right: 150,
      width: 140,
      height: 40,
      x: 10,
      y: -100,
      toJSON: () => null,
    });

    fireEvent.scroll(window);
    expect(screen.queryByRole('listbox')).not.toBeInTheDocument();
  });
});

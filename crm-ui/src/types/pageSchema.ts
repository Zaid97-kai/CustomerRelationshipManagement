// ── Page Schema — persisted as JSON, transferable between environments ─────────

export type DisplayType =
  | 'text' | 'textarea' | 'password'
  | 'number'
  | 'toggle' | 'checkbox'
  | 'date' | 'datetime' | 'time'
  | 'select' | 'radio'
  | 'lookup'
  | 'email' | 'url' | 'phone'
  | 'color' | 'code';

export const DISPLAY_TYPES_FOR: Record<string, DisplayType[]> = {
  String:   ['text', 'textarea', 'password'],
  Int:      ['number'],
  Long:     ['number'],
  Decimal:  ['number'],
  Money:    ['number'],
  Bool:     ['toggle', 'checkbox'],
  DateTime: ['datetime'],
  Date:     ['date'],
  Time:     ['time'],
  Guid:     ['lookup', 'text'],
  Json:     ['code', 'textarea'],
  Email:    ['email', 'text'],
  Url:      ['url', 'text'],
  Phone:    ['phone', 'text'],
  Color:    ['color', 'text'],
  Enum:      ['select', 'radio'],
  Binary:    [],
  Reference: ['lookup'],
};

export const DISPLAY_TYPE_LABEL: Record<DisplayType, string> = {
  text:     'Text Input',
  textarea: 'Text Area',
  password: 'Password',
  number:   'Number',
  toggle:   'Toggle',
  checkbox: 'Checkbox',
  date:     'Date Picker',
  datetime: 'Date & Time',
  time:     'Time Picker',
  select:   'Dropdown',
  radio:    'Radio Group',
  lookup:   'Related Record',
  email:    'Email',
  url:      'URL',
  phone:    'Phone',
  color:    'Color Picker',
  code:     'Code Editor',
};

export function defaultDisplayType(fieldType: string): DisplayType {
  return DISPLAY_TYPES_FOR[fieldType]?.[0] ?? 'text';
}

export interface VisibilityCondition {
  fieldName: string;
  op: '=' | '!=' | 'empty' | 'not-empty';
  value: string;
}

export interface PageFieldItem {
  id: string;
  kind: 'field';
  fieldId: string;
  fieldName: string;
  fieldType: string;
  displayType: DisplayType;
  label: string;
  placeholder: string;
  helpText: string;
  required: boolean;
  readOnly: boolean;
  colSpan: 1 | 2 | 3;
  allowedValues?: string[];       // for select/radio
  referenceEntityName?: string;   // for lookup (Reference FK) fields
  visibility?: VisibilityCondition;
}

export interface PageSpacerItem {
  id: string;
  kind: 'spacer';
  colSpan: 1 | 2 | 3;
}

export type PageItem = PageFieldItem | PageSpacerItem;

export interface PageSection {
  id: string;
  title: string;
  collapsible: boolean;
  columns: 1 | 2 | 3;
  items: PageItem[];
}

export interface PageSchema {
  id: string;
  name: string;
  entityName: string;
  title: string;
  version: number;
  createdAt: string;
  updatedAt: string;
  sections: PageSection[];
}

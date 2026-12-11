export default function SpecialtyStatusBadge({ specialty }) {
  return <span className={'status ' + (specialty.isDeleted || !specialty.isActive ? 'muted' : '')}>{specialty.isDeleted ? 'Đã xóa' : specialty.isActive ? 'Hoạt động' : 'Ngừng hoạt động'}</span>
}


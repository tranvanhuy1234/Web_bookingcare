function userStatus(u) {
  return u.isDeleted ? 'Đã xóa mềm' : !u.isActive ? 'Ngừng hoạt động' : u.isLocked ? 'Tạm khóa' : 'Hoạt động'
}
export default function UserStatusBadge({ user }) { return <span className={'status ' + (user.isDeleted || !user.isActive ? 'muted' : '')}>{userStatus(user)}</span> }


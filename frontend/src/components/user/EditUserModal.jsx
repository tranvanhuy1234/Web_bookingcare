import Modal from '../common/Modal.jsx'
import ProfileForm from './ProfileForm.jsx'
import { userService } from '../../services/userService.js'
export default function EditUserModal({ user, onClose, onSaved }) {
  return <Modal title="Chỉnh sửa người dùng" onClose={onClose}><ProfileForm profile={user} onSave={async body => { await userService.updateUser(user.id, body); onSaved(); onClose() }} /></Modal>
}


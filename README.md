Shaban
Администратор
изменять свой пароль
изменять данные своего аккаунта создавать аккаунты удалять аккаунты изменять роли аккаунтам заблокировать или разблокировать аккаунты получать список всех пользователей получать список всех групп и управлять ими создавать группы
добавлять в группу преподавателя или пользователя удалять группы удалять преподавателя или пользователя из группы

Модератор
изменять пароль своего аккаунта изменять данные своего аккаунта удалять только свой аккаунты или аккаунты преподавателей или пользователей

Преподаватель
изменять пароль своего аккаунта удалять свой аккаунты изменять данные своего аккаунта просматривать всех пользователей своей группы

Пользователь
изменять пароль своего аккаунта изменять данные своего аккаунта удалять свой аккаунт

1. Логин администратора
POST http://localhost:5050/api/auth/login Content-Type: application/json

{ "email": "admin@platform.local", "password": "Admin@123456" }

💡 Скопируйте token из ответа и добавьте в заголовок: Authorization: Bearer {token}

2. Публичная регистрация (роль User)
POST http://localhost:5050/api/auth/register

{ "email": "john@test.com", "password": "Pass123", "fullName": "John Doe" }

3. [Admin] Создать аккаунт с ролью Teacher
POST http://localhost:5050/api/users Authorization: Bearer {admin_token}

{ "email": "teacher@test.com", "password": "Pass123", "fullName": "Anna Smith", "role": "Teacher" }

4. [Admin] Изменить роль пользователя
PUT http://localhost:5050/api/users/{userId}/role Authorization: Bearer {admin_token}

{ "newRole": "Moderator" }

5. [Admin/Moderator] Заблокировать пользователя
PUT http://localhost:5050/api/users/{userId}/block Authorization: Bearer {token}

{ "isBlocked": true }

6. Изменить свой профиль
PUT http://localhost:5050/api/users/{myUserId}/profile Authorization: Bearer {my_token}

{ "fullName": "New Name", "bio": "About me" }

7. Изменить свой пароль
PUT http://localhost:5050/api/users/{myUserId}/password Authorization: Bearer {my_token}

{ "currentPassword": "OldPass123", "newPassword": "NewPass456" }

8. [Admin] Создать группу
POST http://localhost:5050/api/groups Authorization: Bearer {admin_token}

{ "name": "Группа A", "description": "Первый курс" }

9. [Admin/Moderator] Добавить пользователя в группу
POST http://localhost:5050/api/groups/{groupId}/members Authorization: Bearer {admin_token}

{ "userId": "{teacherOrUserId}" }

10. [Teacher] Просмотр участников своей группы
GET http://localhost:5050/api/groups/{groupId}/members Authorization: Bearer {teacher_token}

11. [Admin] Удалить пользователя
DELETE http://localhost:5050/api/users/{userId} Authorization: Bearer {admin_token}

12. [Admin] Получить всех пользователей
GET http://localhost:5050/api/users Authorization: Bearer {admin_token}

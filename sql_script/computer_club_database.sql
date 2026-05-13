Скрипт создания БД

create tablespace tablespace_computer_club location 'C:\\tablespace_computer_club';
create database computer_club tablespace tablespace_computer_club;
create schema club_stuff;
set search_path = club_stuff;

create domain correct_email as varchar(100)
check (value ~ '^[a-zA-Z0-9._–]+@[a-zA-Z0-9]+\.[a-zA-Z]{2,}$');
create domain correct_number as char(12)
check (value ~ '^\+[0-9]{11}$');
create domain correct_money as decimal(10,2)
check (value >= 0);
create domain correct_interval as interval
check (value > interval '0 seconds');

create table role (
role_code serial primary key,
designation varchar(50) check (designation in ('администратор', 'клиент')) unique not null
);

create table account (
account_code serial primary key,
role_code integer not null,
foreign key (role_code) references role(role_code)
on delete restrict
on update cascade,
surname varchar(50) not null,
name varchar(50) not null,
patronymic varchar(50),
email correct_email unique not null,
number correct_number unique not null,
password varchar(100) not null,
balance correct_money not null default 0,
available_minutes interval not null
);

create table computer (
computer_code serial primary key,
specifications text not null,
status varchar(50) check (status in ('занят', 'свободен')) not null
);

create table tariff (
tariff_code serial primary key,
cost correct_money not null,
name_tariff varchar(30) unique not null,
description text not null,
amount_of_time_included correct_interval not null
);

create table session (
session_code serial primary key,
account_code integer not null,
computer_code integer not null,
foreign key(account_code) references account(account_code)
on delete cascade
on update cascade,
foreign key(computer_code) references computer(computer_code)
on delete restrict
on update cascade,
tariff_code integer not null,
foreign key(tariff_code) references tariff(tariff_code)
on delete restrict
on update cascade,
start_of_current_session timestamp not null,
end_of_current_session timestamp,
expected_end_of_the_current_session timestamp not null
);

create table booking (
booking_code serial primary key,
account_code integer not null,
foreign key(account_code) references account(account_code)
on delete cascade
on update cascade,
computer_code integer not null,
foreign key(computer_code) references computer(computer_code)
on delete cascade
on update cascade,
start_date timestamp not null,
end_date timestamp not null,
booking_date timestamp not null,
constraint correct_booking check (end_date > start_date)
);

create table payment (
payment_code serial primary key,
account_code integer not null,
foreign key(account_code) references account(account_code)
on delete restrict
on update cascade,
amount correct_money not null,
payment_date timestamp not null default current_timestamp,
payment_type varchar(50) check (payment_type in ('начисление денег на баланс', 'списание денег с баланса')) not null,
status varchar(50) check (status in ('на рассмотрении', 'успешно', 'неудачно')) not null 
);

Функции

1.	Функция проверки доступности компьютера
create or replace function club_stuff.is_computer_available(
    computer_code_r integer,
    start_time_r timestamp,
    end_time_r timestamp
)
returns boolean as $$
begin
    if exists (
        select 1 from club_stuff.session s
        where s.computer_code = computer_code_r
          and s.end_of_current_session is null
          and s.expected_end_of_the_current_session > localtimestamp
          and s.start_of_current_session < end_time_r
          and s.expected_end_of_the_current_session > start_time_r
    ) then
        return false;
    end if;
    if exists (
        select 1 from club_stuff.booking b
        where b.computer_code = computer_code_r
          and b.end_date > localtimestamp
          and b.start_date < end_time_r
          and b.end_date > start_time_r
    ) then
        return false;
    end if;
    return true;
end;
$$ language plpgsql;

2.	Функция начала сессии
create or replace function club_stuff.start_session(
    account_code_r integer,
    computer_code_r integer,
    tariff_code_r integer
)
returns void as $$
declare
    available_minutes_p interval;
    computer_status_p varchar(50);
    tariff_time_p interval;
    expected_end_p timestamp;
    existing_session_p boolean;
begin
    select exists (
        select 1 from club_stuff.session s
        where s.account_code = account_code_r
          and s.end_of_current_session is null
    ) into existing_session_p;
    if existing_session_p then
        raise exception 'у вас уже есть активная сессия';
    end if;
    delete from club_stuff.booking
    where account_code = account_code_r
        and computer_code = computer_code_r
        and start_date <= localtimestamp
        and end_date > localtimestamp;
    select status into computer_status_p
    from club_stuff.computer
    where computer_code = computer_code_r
    for update;
    if not found then
        raise exception 'компьютер % не найден', computer_code_r;
    end if;
    if not club_stuff.is_computer_available(
        computer_code_r, 
        localtimestamp, 
        localtimestamp + interval '1 minute'
    ) then
        raise exception 'компьютер % занят', computer_code_r;
    end if;
    select available_minutes into available_minutes_p
    from club_stuff.account
    where account_code = account_code_r
    for update;
    if available_minutes_p < interval '1 minute' then
        raise exception 'недостаточно доступных минут: %', available_minutes_p;
    end if;
    select amount_of_time_included into tariff_time_p
    from club_stuff.tariff
    where tariff_code = tariff_code_r;
    if not found then
        raise exception 'тариф с кодом % не найден', tariff_code_r;
    end if;
    update club_stuff.computer
    set status = 'занят'
    where computer_code = computer_code_r;
    expected_end_p := localtimestamp + least(available_minutes_p, tariff_time_p);
    insert into club_stuff.session (
        account_code, 
        computer_code, 
        tariff_code,
        start_of_current_session,
        expected_end_of_the_current_session
    ) values (
        account_code_r,
        computer_code_r,
        tariff_code_r,
        localtimestamp,
        expected_end_p
    );
    raise notice 'Сессия начата. Номер аккаунта: %, номер компьютера: %, ожидаемое время окончания: %', account_code_r, computer_code_r, expected_end_p;
end;
$$ language plpgsql;

3.	Функция завершения сессии
create or replace function club_stuff.end_session(
    account_code_r integer,
    computer_code_r integer
)
returns interval as $$
declare
    session_code_p integer;
    start_time_p timestamp;
    used_interval_p interval;
begin
    select session_code, start_of_current_session 
    into session_code_p, start_time_p
    from club_stuff.session
    where account_code = account_code_r
      and computer_code = computer_code_r
      and end_of_current_session is null
    for update;
    if not found then
        raise exception 'активная сессия для аккаунта % на компьютере % не найдена', account_code_r, computer_code_r;
    end if;
    used_interval_p := localtimestamp - start_time_p;
    update club_stuff.account
    set available_minutes = available_minutes - used_interval_p
    where account_code = account_code_r;
    update club_stuff.session
    set end_of_current_session = localtimestamp
    where session_code = session_code_p;
    raise notice 'Сессия завершена. Использовано времени: %', used_interval_p;
    return used_interval_p;
end;
$$ language plpgsql;

4.	Функция покупки тарифа
create or replace function club_stuff.buy_tariff(
    account_code_r integer,
    tariff_code_r integer
)
returns void as $$
declare
    tariff_cost_p club_stuff.correct_money;
    time_included_p club_stuff.correct_interval;
    current_balance_p club_stuff.correct_money;
    tariff_name_p varchar(30);
begin
        select cost, amount_of_time_included, name_tariff
        into tariff_cost_p, time_included_p, tariff_name_p
        from club_stuff.tariff
        where tariff_code = tariff_code_r
        for update;
        if not found then
            raise exception 'Тариф с кодом % не найден', tariff_code_r;
        end if;
        select balance into current_balance_p
        from club_stuff.account
        where account_code = account_code_r
        for update;
        if current_balance_p < tariff_cost_p then
            raise exception 'Недостаточно средств на балансе, требуется: % руб., доступно: % руб.', tariff_cost_p, current_balance_p;
        end if;
        update club_stuff.account
        set balance = balance - tariff_cost_p
        where account_code = account_code_r;
        update club_stuff.account
        set available_minutes = available_minutes + time_included_p
        where account_code = account_code_r;
        insert into club_stuff.payment (account_code, amount, status, payment_date, payment_type)
        values (account_code_r, tariff_cost_p, 'успешно', localtimestamp, 'списание денег с баланса');
        raise notice 'Тариф "%" успешно приобретен, списано: % руб., добавлено минут на аккаунт: %', tariff_name_p, tariff_cost_p, time_included_p;
end;
$$ language plpgsql;

5.	Функция пополнения баланса
create or replace function club_stuff.add_balance(
    account_code_r integer,
    amount_r correct_money
)
returns void as $$
begin
    if amount_r <= 0 then
        raise exception 'сумма пополнения должна быть положительной';
    end if;

    update club_stuff.account
    set balance = balance + amount_r
    where account_code = account_code_r;
    insert into club_stuff.payment (account_code, amount, status, payment_date, payment_type)
    values (account_code_r, amount_r, 'успешно', localtimestamp, 'начисление денег на баланс');
    raise notice 'Баланс аккаунта номер % пополнен на % руб.', account_code_r, amount_r;
end;
$$ language plpgsql;

6.	Функция завершения просроченных сессий
create or replace function club_stuff.end_expired_sessions()
returns void as $$
declare
    session_record_p record;
    count_p integer := 0;
begin
    for session_record_p in
        select account_code, computer_code
        from club_stuff.session
        where end_of_current_session is null
          and expected_end_of_the_current_session < localtimestamp
        for update
    loop
        begin
            perform club_stuff.end_session(
                session_record_p.account_code,
                session_record_p.computer_code
            );
            count_p := count_p + 1;
        exception
            when others then
                raise notice 'Ошибка при завершении сессии %-%: %', session_record_p.account_code, session_record_p.computer_code, sqlerrm;
        end;
    end loop;
    if count_p > 0 then
        raise notice 'Завершено % просроченных сессий', count_p;
    end if;
end;
$$ language plpgsql;

7.	Функция создания брони
create or replace function club_stuff.create_booking(
    account_code_r integer,
    computer_code_r integer,
    start_date_r timestamp,
    end_date_r timestamp
)
returns integer as $$
declare
    booking_code_p integer;
    duration_p interval;
    booking_count_p integer;
    max_future_bookings_p integer := 1;
    max_days_ahead_p integer := 7;
    max_duration_r interval := interval '6 hours';
    temporary_p integer;
begin
    select account_code into temporary_p
    from club_stuff.account 
    where account_code = account_code_r 
    for update;
    if not found then
        raise exception 'аккаунт % не найден', account_code_r;
    end if;
    select computer_code into temporary_p
    from club_stuff.computer 
    where computer_code = computer_code_r 
    for update;
    if not found then
        raise exception 'компьютер % не найден', computer_code_r;
    end if;
    duration_p := end_date_r - start_date_r;
    if start_date_r >= end_date_r then
        raise exception 'время окончания должно быть позже времени начала';
    end if;
    if start_date_r < localtimestamp then
        raise exception 'нельзя бронировать компьютер в прошлом';
    end if;
    if duration_p > max_duration_r then
        raise exception 'максимальная длительность бронирования: %', max_duration_r;
    end if;
    if start_date_r > localtimestamp + (max_days_ahead_p || ' days')::interval then
        raise exception 'нельзя бронировать более чем на % дней вперед', max_days_ahead_p;
    end if;
    select count(*) into booking_count_p
    from club_stuff.booking
    where account_code = account_code_r
      and start_date >= current_date
      and end_date > localtimestamp;
    if booking_count_p >= max_future_bookings_p then
        raise exception 'Превышен лимит активных бронирований, их максимальное количество для одного аккаунта: %', max_future_bookings_p;
    end if;
    insert into club_stuff.booking (
        account_code, 
        computer_code, 
        start_date, 
        end_date, 
        booking_date
    ) values (
        account_code_r,
        computer_code_r,
        start_date_r,
        end_date_r,
        localtimestamp
    )
    returning booking_code into booking_code_p;
    raise notice 'Бронирование успешно создано, номер бронирования: %, номер компьютера: %, промежуток бронирования: % - %', booking_code_p, computer_code_r, start_date_r, end_date_r;
    return booking_code_p;
exception
    when others then
        raise exception 'Ошибка при создании бронирования: %', sqlerrm;
end;
$$ language plpgsql;

8.	Функция удаления брони
create or replace function club_stuff.cancel_booking(
    booking_code_r integer
)
returns void as $$
declare
    account_code_p integer;
    computer_code_p integer;
    start_date_p timestamp;
    end_date_p timestamp;
begin
    select account_code, computer_code, start_date, end_date 
    into account_code_p, computer_code_p, start_date_p, end_date_p
    from club_stuff.booking
    where booking_code = booking_code_r
    for update;
    if not found then
        raise exception 'бронирование с кодом % не найдено', booking_code_r;
    end if;
    if start_date_p <= localtimestamp then
        raise exception 'невозможно отменить начавшееся бронирование';
    end if;
    delete from club_stuff.booking
    where booking_code = booking_code_r;
    raise notice 'Бронирование номер % отменено', booking_code_r;
exception
    when others then
        raise exception 'Ошибка при отмене бронирования номер: %', sqlerrm;
end;
$$ language plpgsql;

Триггеры

1. Триггер проверки доступности компьютера при бронировании
create or replace function club_stuff.check_computer_availability_booking()
returns trigger as $$
begin
    if not club_stuff.is_computer_available(new.computer_code, new.start_date, new.end_date) then
        raise exception 'Компьютер номер % занят в выбранный промежуток времени (% - %)', new.computer_code, new.start_date, new.end_date;
    end if;
    return new;
end;
$$ language plpgsql;

drop trigger if exists trigger_check_booking on club_stuff.booking;
create trigger trigger_check_booking
before insert on club_stuff.booking
for each row
execute function club_stuff.check_computer_availability_booking();

2. Триггер обновления статуса компьютера
create or replace function club_stuff.update_computer_status()
returns trigger as $$
begin
    if tg_op = 'UPDATE'
       and old.end_of_current_session is null 
       and new.end_of_current_session is not null then
        update club_stuff.computer
        set status = 'свободен'
        where computer_code = new.computer_code;
    end if;
    return new;
end;
$$ language plpgsql;

drop trigger if exists trigger_update_computer_status on club_stuff.session;
create trigger trigger_update_computer_status
after update on club_stuff.session
for each row
execute function club_stuff.update_computer_status();

3. Триггер проверки неотрицательности баланса
create or replace function club_stuff.check_balance_not_negative()
returns trigger as $$
begin
    if new.balance < 0 then
        raise exception 'Баланс не может быть отрицательным, текущий баланс: % руб.', new.balance;
    end if;
    return new;
end;
$$ language plpgsql;

drop trigger if exists trigger_check_balance on club_stuff.account;
create trigger trigger_check_balance
before update of balance on club_stuff.account
for each row
execute function club_stuff.check_balance_not_negative();

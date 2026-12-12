Feature: Find a distribution point
	In order to receive help by myself
	As a Soul In Need (without any account)
	I want to find the distribution points around me (scenario AB → PDD)

Background:
	Given the intermediary "Restos"
	And "Restos" declared the distribution point "Soup kitchen Sablon" distributing "Food,Hygiene" at latitude 50.8399 and longitude 4.3555

Scenario: An anonymous visitor finds the distribution points nearby
	When an anonymous visitor searches distribution points within 2000 meters of latitude 50.8466 and longitude 4.3528
	Then the distribution point "Soup kitchen Sablon" is listed

Scenario: The distribution points are filtered by category
	When an anonymous visitor searches "Clothing" distribution points within 2000 meters of latitude 50.8466 and longitude 4.3528
	Then no distribution point is listed

Scenario: A closed distribution point is not listed
	Given "Restos" closes the distribution point "Soup kitchen Sablon"
	When an anonymous visitor searches distribution points within 2000 meters of latitude 50.8466 and longitude 4.3528
	Then no distribution point is listed

Scenario: A Sensitive Soul who is not an intermediary cannot declare a distribution point
	When "Bob" declares the distribution point "My garage" distributing "Clothing" at latitude 50.84 and longitude 4.35
	Then the request is rejected as forbidden

Scenario: Only the manager of a distribution point can modify it
	Given the intermediary "OtherCharity"
	When "OtherCharity" closes the distribution point "Soup kitchen Sablon"
	Then the request is rejected as forbidden

Scenario: An administrator can modify any distribution point
	Given the administrator "Admin"
	When "Admin" closes the distribution point "Soup kitchen Sablon"
	Then the distribution point "Soup kitchen Sablon" is closed

Scenario: The search engines know the open distribution points only
	Given "Restos" declared the distribution point "Fridge Midi" distributing "Food" at latitude 50.8360 and longitude 4.3360
	And "Restos" closes the distribution point "Soup kitchen Sablon"
	Then the distribution point "Fridge Midi" is published to the search engines
	And the distribution point "Soup kitchen Sablon" is not published to the search engines
